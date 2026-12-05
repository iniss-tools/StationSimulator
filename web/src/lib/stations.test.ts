import { expect, test } from "bun:test";
import {
  belongsTo,
  effectiveStation,
  groupByStation,
  hasStationChoice,
  isStationPlace,
  sortStations,
  stationName,
  stationOf,
  stationOptions,
  stationValue,
} from "./stations";

const lipovec = { number: 54000, name: "Lipovec", audio: ["Lipovec rozhlas"] };
const brezno = { number: 55000, name: "Brezno", audio: [] };
const brezno2 = { number: 56000, name: "Brezno", audio: [] };

test("stanice podla nazvu, rovnake nazvy podla cisla", () => {
  expect(sortStations([brezno2, lipovec, brezno], "sk").map((s) => s.number)).toEqual([55000, 56000, 54000]);
});

test("vyber stanice az pri dvoch staniciach a len znamej stanice", () => {
  expect(hasStationChoice([lipovec])).toBe(false);
  expect(hasStationChoice([lipovec, brezno])).toBe(true);
  expect(effectiveStation(54000, [lipovec, brezno])).toBe(54000);
  // stanica zo stareho vyberu, ktoru simulator uz nema, alebo jedina stanica = vsetky
  expect(effectiveStation(99999, [lipovec, brezno])).toBeNull();
  expect(effectiveStation(54000, [lipovec])).toBeNull();
  expect(effectiveStation(null, [lipovec, brezno])).toBeNull();
});

test("zariadenie patri k stanici aj cez okruhy ustredne", () => {
  const controller = { stations: [54000, 55000] };
  expect(belongsTo(controller, 55000)).toBe(true);
  expect(belongsTo({ stations: [54000] }, 55000)).toBe(false);
  expect(belongsTo({ stations: [] }, null)).toBe(true);
  expect(stationName([lipovec], 54000)).toBe("Lipovec");
  expect(stationName([lipovec], 12345)).toBe("12345");
});

test("miesto v archive hlaseni: stanica, jej cislo, audio linka alebo fronta", () => {
  expect(isStationPlace(lipovec, " lipovec ")).toBe(true);
  expect(isStationPlace(lipovec, "54000")).toBe(true);
  expect(isStationPlace(lipovec, "LIPOVEC ROZHLAS")).toBe(true);
  expect(isStationPlace(lipovec, "Brezno")).toBe(false);
  expect(isStationPlace(lipovec, "")).toBe(false);
});

test("vyber stanice: bez stanice, neznama ostava, stanice s cislom", () => {
  expect(stationOptions([lipovec], 99000, "bez")).toEqual([
    { value: "", label: "bez" },
    { value: "99000", label: "99000" },
    { value: "54000", label: "Lipovec (54000)" },
  ]);
  expect(stationOf(stationValue(54000))).toBe(54000);
  expect(stationOf(stationValue(null))).toBeNull();
});

test("skupiny v poradi stanic, ustredna vo viacerych, bez stanice na konci", () => {
  const a = { id: "a", stations: [54000] };
  const controller = { id: "c", stations: [54000, 55000] };
  const none = { id: "n", stations: [] };
  const unknown = { id: "u", stations: [77000] };
  const groups = groupByStation([none, a, controller, unknown], sortStations([lipovec, brezno, brezno2], "sk"));
  expect(groups.map((g) => [g.station?.number ?? null, g.items.map((i) => i.id)])).toEqual([
    [55000, ["c"]],
    [54000, ["a", "c"]],
    [null, ["n", "u"]],
  ]);
});
