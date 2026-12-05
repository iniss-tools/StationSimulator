// Snimky clanku Viac stanic: server INISS2 s dvoma stanicami - tabule ukazkovej stanice patria Dolnemu Mestu, linka 11
// s dvoma tabulami Hornej Vsi. Vyber stanice v zahlavi a pole Stanica v okne tabule. Subor si stanice a linku zalozi sam
// a na konci ich odstrani - ostatne snimky ukazkovej stanice sa nemenia.
import { connect, createServer, type Socket } from "node:net";
import { expect, request, test } from "@playwright/test";
import { API_HEADERS, elenFrame } from "../e2e/helpers";
import type { BoardDto, SetBoardRequest, StateDto } from "../src/api/generated/types.gen";
import { cp1250, elenAt } from "./frames";
import { DOCSHOTS_SERVER } from "./server";
import { open, shot, THEMES } from "./shoot";

const DOLNE_MESTO = 5400010;
const HORNA_VES = 5400020;
const LINE = 11;

/** Stlpce v bodoch tabule: vlak, ciel, cas, kolaj (odchody) a vlak, ciel, cas (nastupiste) - ako v ukazkovej stanici. */
const HALL = [0, 40, 110, 146];
const PLATFORM = [0, 40, 110];

/** Riadky tabule ELEN zhora (ELEN ich cisluje odspodu), kazdy stlpec na svojej polohe. */
const elenRows = (address: number, x: number[], rows: string[][]) =>
  rows.map((texts, i) => elenFrame(address, 1, [0x80 | (rows.length - i), ...texts.flatMap((text, c) => [...elenAt(x[c]), 0x1b, 0x52, ...cp1250(text)])]));

/** Tabule Hornej Vsi: rozmer a pismo ako tabule ukazkovej stanice (odchody v hale, nastupiste). */
const BOARDS = [
  {
    address: 1,
    name: "Odchody – Horná Ves",
    like: "1-1",
    frames: elenRows(1, HALL, [
      ["Os 4203", "Trnava", "10:21", "1"],
      ["Os 4207", "Senica", "11:12", "2"],
    ]),
  },
  { address: 2, name: "Nástupište 1 – Horná Ves", like: "2-3", frames: elenRows(2, PLATFORM, [["Os 4203", "Trnava", "10:21"], ["Galanta, Trnava"]]) },
];

let socket: Socket | undefined;

function free(port: number): Promise<boolean> {
  return new Promise((resolve) => {
    const probe = createServer();
    probe.once("error", () => resolve(false));
    probe.listen(port, "0.0.0.0", () => probe.close(() => resolve(true)));
  });
}

const boardRequest = (b: BoardDto, station: number | null): SetBoardRequest => ({
  line: b.line,
  address: b.address,
  manufacturer: b.manufacturer,
  name: b.name,
  profile: b.profile,
  design: b.design,
  fault: b.fault,
  secondAddress: b.secondAddress,
  station,
});

test.beforeAll(async () => {
  test.setTimeout(60_000);
  const api = await request.newContext({ baseURL: DOCSHOTS_SERVER.url, extraHTTPHeaders: API_HEADERS });
  const imported = await api.post("/api/station", {
    data: {
      lines: [],
      boards: [],
      logFolder: null,
      xmlTables: [],
      stations: [
        { number: DOLNE_MESTO, name: "Dolné Mesto", audio: [] },
        { number: HORNA_VES, name: "Horná Ves", audio: [] },
      ],
    },
  });
  if (!imported.ok()) throw new Error(`Stanice: ${await imported.text()}`);

  // tabule ukazkovej stanice patria Dolnemu Mestu
  const state = (await (await api.get("/api/state")).json()) as StateDto;
  for (const b of state.boards) {
    const response = await api.put(`/api/boards/${b.line}/${b.address}`, { data: boardRequest(b, DOLNE_MESTO) });
    if (!response.ok()) throw new Error(`Stanica tabule ${b.id}: ${await response.text()}`);
  }

  const port = (await free(47000 + LINE)) ? 47000 + LINE : 48000 + LINE;
  const line = await api.put(`/api/lines/${LINE}`, {
    data: {
      number: LINE,
      tableClass: 4,
      endpoint: `TCP://0.0.0.0:${port}`,
      name: "Horná Ves",
      mode: "display",
      autoLearn: true,
      manufacturer: "ELEN",
      mirror: null,
    },
  });
  if (!line.ok()) throw new Error(`Linka ${LINE}: ${await line.text()}`);
  for (const b of BOARDS) {
    const like = state.boards.find((x) => x.id === b.like)!;
    // celo s nazvom stanice z udajov ukazkovej stanice - tu Horna Ves
    const faceValues =
      like.profile.faceValues && Object.fromEntries(Object.entries(like.profile.faceValues).map(([k, v]) => [k, v === "Dolné Mesto" ? "Horná Ves" : v]));
    const response = await api.put(`/api/boards/${LINE}/${b.address}`, {
      data: { ...boardRequest(like, HORNA_VES), line: LINE, address: b.address, name: b.name, design: null, profile: { ...like.profile, faceValues } },
    });
    if (!response.ok()) throw new Error(`Tabula ${LINE}-${b.address}: ${await response.text()}`);
  }
  await api.dispose();

  // INISS posle tabuliam Hornej Vsi obsah, spojenie ostava otvorene (linka bez upozornenia na vypadok)
  await new Promise((r) => setTimeout(r, 1500));
  socket = connect(port, "127.0.0.1");
  await new Promise<void>((resolve, reject) => socket!.once("connect", resolve).once("error", reject));
  let replies = 0;
  socket.on("data", (data: Buffer) => (replies += data.length));
  for (const frame of BOARDS.flatMap((b) => b.frames)) {
    const before = replies;
    socket.write(Buffer.from(frame));
    for (let i = 0; i < 50 && replies === before; i++) await new Promise((r) => setTimeout(r, 20));
  }
});

test.afterAll(async () => {
  socket?.destroy();
  const api = await request.newContext({ baseURL: DOCSHOTS_SERVER.url, extraHTTPHeaders: API_HEADERS });
  await api.delete(`/api/lines/${LINE}`);
  const state = (await (await api.get("/api/state")).json()) as StateDto;
  for (const b of state.boards) await api.put(`/api/boards/${b.line}/${b.address}`, { data: boardRequest(b, null) });
  // stanice bez zariadeni, ktore v novom nacitani nie su, zmiznu
  await api.post("/api/station", { data: { lines: [], boards: [], logFolder: null, xmlTables: [], stations: [] } });
  await api.dispose();
});

for (const theme of THEMES) {
  test(`vyber stanice (${theme})`, async ({ page }) => {
    await open(page, "/devices", theme);
    await page.locator("header").getByRole("combobox", { name: "Stanica" }).click();
    await page.getByRole("option", { name: "Horná Ves", exact: true }).click();
    await expect(page.locator("[data-slot=card]").filter({ hasText: "Odchody – hala" })).toHaveCount(0);
    await expect(page.locator("[data-slot=card]").filter({ hasText: "Odchody – Horná Ves" })).toBeVisible();
    // zoznam stanic otvoreny nad zariadeniami zvolenej stanice
    await page.locator("header").getByRole("combobox", { name: "Stanica" }).click();
    await expect(page.getByRole("option", { name: "Všetky stanice" })).toBeVisible();
    await shot(page, "viac-stanic/vyber-stanice", theme);
  });

  test(`stanica tabule (${theme})`, async ({ page }) => {
    await open(page, "/devices", theme);
    const card = page.locator("[data-slot=card]").filter({ hasText: "Nástupište 1 – Horná Ves" });
    await card.getByRole("button", { name: "Upraviť" }).click();
    const dialog = page.getByRole("dialog");
    await expect(dialog.getByRole("combobox", { name: "Stanica" })).toContainText("Horná Ves (5400020)");
    await shot(page, "viac-stanic/stanica-tabule", theme, { target: dialog });
  });
}
