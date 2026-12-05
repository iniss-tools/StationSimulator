// Nova schema stanice: nazov, stanica servera INISS2 a volitelne navrh rozmiestnenia zariadeni (stanice), ktore simulator pozna.
import { useState } from "react";
import { useMutation } from "@tanstack/react-query";
import { createStationSchema, errorText, getStationSchemasQueryKey, queryClient, type StationSchemaDto } from "@/api";
import { useStation, useStations } from "@/app/station-choice";
import { CheckField, FormField } from "@/components/common/form-field";
import { FormDialog } from "@/components/common/form-dialog";
import { OptionSelect } from "@/components/common/option-select";
import { Input } from "@/components/ui/input";
import { t } from "@/i18n";
import { belongsTo, stationOf, stationOptions, stationValue } from "@/lib/stations";
import { autoLayout, DEFAULT_BACKGROUND, type SchemaLive } from "./schema";

/** Rozmer prazdneho platna. */
const EMPTY_SIZE = { width: 1600, height: 900 };

export function NewSchemaDialog({ live, onClose, onCreated }: { live: SchemaLive; onClose: () => void; onCreated: (schema: StationSchemaDto) => void }) {
  const stations = useStations();
  const chosen = useStation();
  const [name, setName] = useState("");
  // nova schema patri stanici zvolenej v zahlavi
  const [station, setStation] = useState(chosen);
  // navrh rozmiestnenia len so zariadeniami stanice (bez tabul bez stanice), jej okruhmi a linkami s nimi
  const boards = live.boards.filter((b) => belongsTo(b, station));
  const [devices, setDevices] = useState(boards.length > 0);
  const layout = devices && boards.length > 0;
  const create = useMutation({
    mutationFn: async () => {
      const body = layout ? autoLayout(name, { lines: live.lines, boards }, station) : { name, station, ...EMPTY_SIZE, elements: [], ...DEFAULT_BACKGROUND };
      return (await createStationSchema({ body, throwOnError: true })).data;
    },
    onSuccess: async (schema) => {
      await queryClient.invalidateQueries({ queryKey: getStationSchemasQueryKey() });
      onCreated(schema);
      onClose();
    },
  });

  return (
    <FormDialog
      title={t("schema.new.title")}
      onClose={onClose}
      onSubmit={() => create.mutate()}
      busy={create.isPending}
      error={create.error ? errorText(create.error) : null}
      submitLabel={t("schema.new.submit")}
    >
      <FormField label={t("field.name")}>
        <Input value={name} onChange={(e) => setName(e.target.value)} maxLength={100} autoFocus placeholder={t("schema.new.placeholder")} />
      </FormField>
      {stations.length > 0 && (
        <FormField label={t("field.station")}>
          <OptionSelect
            value={stationValue(station)}
            onValueChange={(value) => setStation(stationOf(value))}
            options={stationOptions(stations, station, t("station.none"))}
            className="w-full"
          />
        </FormField>
      )}
      <CheckField
        label={t("schema.new.devices")}
        hint={t("schema.new.devices.hint")}
        checked={layout}
        onCheckedChange={setDevices}
        disabled={boards.length === 0}
      />
    </FormDialog>
  );
}
