// Zvolena stanica v zahlavi (server INISS2 s viacerymi stanicami) - plati pre tento prehliadac a stranky s filtrom stanice.
import { useMemo, useSyncExternalStore } from "react";
import { useSimulatorState, type StationDto } from "@/api";
import { locale } from "@/i18n";
import { effectiveStation, sortStations } from "@/lib/stations";

const KEY = "stationsimulator.station";
const listeners = new Set<() => void>();

function stored(): number | null {
  try {
    const value = Number(localStorage.getItem(KEY));
    return Number.isInteger(value) && value > 0 ? value : null;
  } catch {
    return null;
  }
}

let chosen = stored();

function useStoredStation(): number | null {
  return useSyncExternalStore(
    (listener) => {
      listeners.add(listener);
      return () => listeners.delete(listener);
    },
    () => chosen,
  );
}

/** Zvoli stanicu; null = vsetky stanice. */
export function setStationChoice(station: number | null) {
  chosen = station;
  try {
    if (station === null) localStorage.removeItem(KEY);
    else localStorage.setItem(KEY, String(station));
  } catch {
    // bez uloziska plati len do obnovenia stranky
  }
  listeners.forEach((listener) => listener());
}

/** Stanice simulatora zoradene podla nazvu. */
export function useStations(): StationDto[] {
  const { stations } = useSimulatorState();
  return useMemo(() => sortStations(stations, locale()), [stations]);
}

/** Zvolena stanica s jej audio linkami (filter archivu hlaseni); null = vsetky. */
export function useStationDto(): StationDto | null {
  const station = useStation();
  const { stations } = useSimulatorState();
  return station === null ? null : (stations.find((s) => s.number === station) ?? null);
}

/** Zvolena stanica, ak ju simulator ma (pri jedinej stanici nie je co vyberat); null = vsetky. */
export function useStation(): number | null {
  const stored = useStoredStation();
  const { stations } = useSimulatorState();
  return effectiveStation(stored, stations);
}
