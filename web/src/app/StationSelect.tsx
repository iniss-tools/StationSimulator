// Vyber stanice v zahlavi stranok, ktore zariadenia filtruju podla stanice - len pri serveri INISS2 s viacerymi stanicami.
import { MapPin } from "lucide-react";
import { OptionSelect, type Option } from "@/components/common/option-select";
import { t } from "@/i18n";
import { hasStationChoice } from "@/lib/stations";
import { setStationChoice, useStation, useStations } from "./station-choice";

/** Hodnota vsetkych stanic vo vybere. */
const ALL = "";

export function StationSelect() {
  const stations = useStations();
  const station = useStation();
  if (!hasStationChoice(stations)) return null;

  const options: Option<string>[] = [{ value: ALL, label: t("station.all") }, ...stations.map((s) => ({ value: String(s.number), label: s.name }))];
  return (
    <div className="flex items-center gap-1.5">
      <MapPin className="size-4 shrink-0 text-muted-foreground" aria-hidden />
      <OptionSelect
        size="sm"
        ariaLabel={t("station.label")}
        value={station === null ? ALL : String(station)}
        onValueChange={(value) => setStationChoice(value === ALL ? null : Number(value))}
        options={options}
        className="max-w-56"
      />
    </div>
  );
}
