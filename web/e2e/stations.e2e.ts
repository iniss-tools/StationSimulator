// Server INISS2 s dvoma stanicami: nacitanie stanic z okna Nacitat z INISSu, vyber stanice v zahlavi na strankach
// Zariadenia a Monitor hlaseni (miesto hlasenia moze byt audio linka stanice) a nova schema stanice len s jej zariadeniami.
import { appendFileSync, mkdtempSync, rmSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { expect, test, type Page } from "@playwright/test";
import type { SettingsDto, StateDto, StationSchemaDto } from "../src/api/generated/types.gen";
import { SECOND_STATION, writeIniss2Install } from "../docshots/iniss2-install";
import { API_HEADERS, collectErrors, deleteLine, openPage } from "./helpers";

const LIPOVEC = 5400010;
const HORANY = 5400020;

async function state(page: Page) {
  return (await (await page.request.get("/api/state")).json()) as StateDto;
}

async function chooseStation(page: Page, name: string) {
  await page.locator("header").getByRole("combobox", { name: "Stanica" }).click();
  await page.getByRole("option", { name, exact: true }).click();
}

/** Riadok archivu hlaseni (windows-1250, texty len ASCII, aby stacil latin1). */
const report = (time: string, place: string, train: string) =>
  `<H d="${new Date().toISOString().slice(0, 10)}" c="${time}" u="hlasenie" n="Prichod" s="${place}" t="Os" v="${train}" x="Vlak ${train}" e="OK"/>\r\n`;

test("server INISS2 s viacerymi stanicami: vyber stanice a schema stanice", async ({ page }) => {
  const errors = collectErrors(page);
  const folder = mkdtempSync(join(tmpdir(), "e2e-stations-"));
  const { program, commLines } = writeIniss2Install(folder, SECOND_STATION);
  const log = join(dirname(dirname(commLines)), "LOG");

  await page.goto("/#/");
  const settings = (await (await page.request.get("/api/settings")).json()) as SettingsDto;
  const put = (data: SettingsDto) => page.request.put("/api/settings", { headers: API_HEADERS, data });
  expect((await put({ ...settings, inissProgram: program })).ok()).toBe(true);
  let schema: StationSchemaDto | undefined;

  try {
    // nacitanie: stanice v poradi DirList.xml, nazov druhej zo suboru GV.stanice.XML; ustredna patri obom staniciam
    await openPage(page, "Linky");
    await page.getByRole("button", { name: "Načítať z INISSu" }).click();
    await page.getByRole("dialog").getByRole("button", { name: "Načítať do simulátora" }).click();
    await expect(page.getByText("Linky a tabule z INISSu načítané")).toBeVisible();
    const loaded = await state(page);
    expect(loaded.stations.map((s) => [s.number, s.name])).toEqual([
      [LIPOVEC, "Lipovec"],
      [HORANY, "Horany zastávka"],
    ]);
    expect(loaded.stations[1].audio).toEqual(["Horany rozhlas", "Horany"]);
    expect(loaded.boards.find((b) => b.id === "1-5")?.station).toBe(HORANY);
    expect(loaded.boards.find((b) => b.id === "1-2")?.station).toBe(LIPOVEC);
    expect(loaded.boards.find((b) => b.id === "3-3")?.stations).toEqual([LIPOVEC, HORANY]);

    // vsetky stanice: zariadenia v skupinach po staniciach; zvolena stanica: len jej zariadenia a linky s nimi
    await openPage(page, "Zariadenia");
    const main = page.locator("main");
    await expect(main.getByRole("heading", { name: "Horany zastávka" })).toBeVisible();
    await expect(main.getByRole("heading", { name: "Lipovec" })).toBeVisible();
    await chooseStation(page, "Horany zastávka");
    await expect(main.locator("[data-slot=card]").filter({ hasText: "linka 1 · adresa 5" })).toBeVisible();
    await expect(main.locator("[data-slot=card]").filter({ hasText: "linka 1 · adresa 2" })).toHaveCount(0);
    await expect(main.locator("[data-slot=card]").filter({ hasText: "linka 2 · adresa 10" })).toHaveCount(0);
    await expect(main.getByRole("heading", { name: "Lipovec" })).toHaveCount(0);

    // monitor hlaseni: miesto hlasenia je nazov stanice alebo jej audio linka; volba stanice plati aj na dalsej stranke
    appendFileSync(
      join(log, `REP${new Date().toISOString().slice(0, 10)}.XML`),
      report("06:00:00", "Lipovec", "7813") + report("06:01:00", "Horany rozhlas", "7815") + report("06:02:00", "Lipovec rozhlas", "601"),
      "latin1",
    );
    await openPage(page, "Monitor hlásení");
    await expect(page.getByRole("cell", { name: "Vlak 7815" })).toBeVisible();
    await expect(page.getByText("zobrazených 1 z 3 hlásení dňa")).toBeVisible();
    await chooseStation(page, "Všetky stanice");
    await expect(page.getByText("zobrazených 3 z 3 hlásení dňa")).toBeVisible();

    // nova schema dostane stanicu zo zahlavia a rozmiestni len zariadenia a okruhy tejto stanice
    await chooseStation(page, "Lipovec");
    await openPage(page, "Schéma stanice");
    await page.getByRole("button", { name: "Nová schéma" }).first().click();
    const dialog = page.getByRole("dialog");
    await expect(dialog.getByRole("combobox", { name: "Stanica" })).toContainText("Lipovec (5400010)");
    await dialog.getByRole("textbox").first().fill("E2E Lipovec");
    await dialog.getByRole("button", { name: "Vytvoriť" }).click();
    await expect(page.getByRole("button", { name: "Späť na schému" })).toBeVisible();
    const schemas = (await (await page.request.get("/api/schemas")).json()) as StationSchemaDto[];
    schema = schemas.find((s) => s.name === "E2E Lipovec");
    expect(schema?.station).toBe(LIPOVEC);
    const devices = schema!.elements.filter((e) => e.kind !== "commLine").map((e) => `${e.kind}:${e.line}-${e.address}:${e.circuit}`);
    expect(devices).toContain("board:1-2:");
    expect(devices).toContain("light:3-3:Nástupiště 1");
    expect(devices).not.toContain("board:1-5:");
    expect(devices).not.toContain("light:3-3:Nástupiště Horany");
  } finally {
    if (schema) await page.request.delete(`/api/schemas/${schema.id}`, { headers: API_HEADERS });
    await put(settings);
    for (const line of [1, 2, 3]) await deleteLine(page, line);
    // stanice bez zariadeni, ktore v novom nacitani nie su, zmiznu
    await page.request.post("/api/station", { headers: API_HEADERS, data: { lines: [], boards: [], logFolder: null, xmlTables: [], stations: [] } });
    rmSync(folder, { recursive: true, force: true });
  }

  expect((await state(page)).stations).toEqual([]);
  expect(errors).toEqual([]);
});
