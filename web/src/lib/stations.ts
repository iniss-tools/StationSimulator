// Stanice servera INISS2: zariadenia patria k stanici, stranky ich podla nej filtruju a zoskupuju (ciste funkcie).
import type { BoardDto, StationDto } from "@/api";

/** Stanice zoradene podla nazvu (rovnake nazvy podla cisla). */
export function sortStations(stations: readonly StationDto[], locale?: string): StationDto[] {
  return [...stations].sort((a, b) => a.name.localeCompare(b.name, locale) || a.number - b.number);
}

/** Vyber stanice ma zmysel az pri dvoch staniciach - inak su vsetky zariadenia jednej stanice alebo bez nej. */
export function hasStationChoice(stations: readonly StationDto[]): boolean {
  return stations.length > 1;
}

/** Zvolena stanica, ak ju simulator este ma a vyber ma zmysel; inak null = vsetky. */
export function effectiveStation(stored: number | null, stations: readonly StationDto[]): number | null {
  return stored !== null && hasStationChoice(stations) && stations.some((s) => s.number === stored) ? stored : null;
}

/** Zariadenie patri k stanici (ustredna aj cez svetla a audio linky); null = vsetky stanice. */
export function belongsTo(board: Pick<BoardDto, "stations">, station: number | null): boolean {
  return station === null || board.stations.includes(station);
}

/**
 * Miesto udalosti v archive hlaseni (atribut s) patri k stanici: jej nazov, cislo (stanica bez nazvu), audio linka alebo
 * fronta hlaseni - ako na serveri, bez ohladu na velkost pismen.
 */
export function isStationPlace(station: StationDto, place: string): boolean {
  const value = place.trim().toUpperCase();
  if (!value) return false;
  return value === station.name.toUpperCase() || value === String(station.number) || station.audio.some((a) => a.toUpperCase() === value);
}

/** Nazov stanice podla cisla; neznama stanica = jej cislo. */
export function stationName(stations: readonly StationDto[], number: number): string {
  return stations.find((s) => s.number === number)?.name ?? String(number);
}

/** Hodnota "bez stanice" vo vybere stanice. */
export const NO_STATION = "";

/**
 * Moznosti vyberu stanice zariadenia alebo schemy: bez stanice, stanica, ktoru simulator uz nepozna (ostava vo vybere),
 * a stanice "nazov (cislo)". Hodnota je cislo stanice ako text.
 */
export function stationOptions(stations: readonly StationDto[], current: number | null, none: string): { value: string; label: string }[] {
  const unknown = current !== null && !stations.some((s) => s.number === current) ? [{ value: String(current), label: String(current) }] : [];
  return [{ value: NO_STATION, label: none }, ...unknown, ...stations.map((s) => ({ value: String(s.number), label: `${s.name} (${s.number})` }))];
}

/** Hodnota vyberu stanice podla cisla a spat. */
export const stationValue = (station: number | null) => (station === null ? NO_STATION : String(station));
export const stationOf = (value: string) => (value === NO_STATION ? null : Number(value));

export interface StationGroup<T> {
  /** Stanica skupiny; null = zariadenia bez stanice. */
  station: StationDto | null;
  items: T[];
}

/**
 * Zariadenia po staniciach v poradi `stations` (zoradenych), zariadenia bez stanice na konci. Ustredna viacerych stanic
 * je v skupine kazdej z nich; stanica bez zariadeni skupinu nema.
 */
export function groupByStation<T extends Pick<BoardDto, "stations">>(items: readonly T[], stations: readonly StationDto[]): StationGroup<T>[] {
  const groups: StationGroup<T>[] = stations
    .map((station) => ({ station, items: items.filter((item) => item.stations.includes(station.number)) }))
    .filter((group) => group.items.length > 0);
  const known = new Set(stations.map((s) => s.number));
  const rest = items.filter((item) => !item.stations.some((s) => known.has(s)));
  if (rest.length > 0) groups.push({ station: null, items: rest });
  return groups;
}
