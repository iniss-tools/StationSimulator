// Porovnanie zaznamov - hlasenia: postupnost kazdeho kanala ustredne AK Signal a kazdej fronty rozhlasu vzdialeneho INISSu
// z oboch zaznamov vedla seba, rovnake hlasenia zbalene, pri zmenenom zvyraznene odlisne nahravky a udaje.
import { useMemo, useState } from "react";
import { ChevronDown, ChevronRight } from "lucide-react";
import type { AnnouncementComparisonDto, AnnouncementStepDto, RecordedAnnouncementDto, RecordingSideDto } from "@/api";
import { StatusBadge } from "@/components/common/status-badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { queueLabel } from "@/features/aksignal/queue-label";
import { formatTimeAfter } from "@/lib/format";
import { cn } from "@/lib/utils";
import { t } from "@/i18n";
import { announcementChanges, elapsed, elapsedSpan, groupSteps, RESULT_TONES, type AnnouncementChanges } from "./compare";

/** Kanal ustredne alebo fronta vzdialeneho INISSu, z ktorej postupnost je. */
function streamLabel(sequence: AnnouncementComparisonDto): string {
  if (sequence.queue !== null) return sequence.queue ? t("compare.queue", { queue: sequence.queue }) : queueLabel(sequence.queue);
  return sequence.channel > 0 ? t("aksignal.channel", { channel: sequence.channel }) : t("aksignal.audio");
}

/** Ako hlasenie skoncilo; hrajuce na konci zaznamu, prerusene pri vzdialenom INISSe. */
function resultText(announcement: RecordedAnnouncementDto, remote: boolean): string {
  if (announcement.result === "playing") return t("compare.announcement.playing");
  return t(remote && announcement.result === "cancelled" ? "remoteaudio.result.break" : `aksignal.result.${announcement.result}`);
}

/** Hlasenie: cas, vysledok, titulok, nahravky s pauzami, okruh a hodnota; odlisne casti zvyraznene. */
function AnnouncementCell({
  announcement,
  side,
  remote,
  changes,
  tone,
}: {
  announcement: RecordedAnnouncementDto | null;
  side: RecordingSideDto;
  remote: boolean;
  changes?: AnnouncementChanges;
  tone?: "removed" | "added";
}) {
  if (!announcement) return <div className="rounded-md border border-dashed p-2 text-xs text-muted-foreground">{t("compare.none")}</div>;
  const changed = tone === "added" ? changes?.b : changes?.a;
  const mark = tone === "added" ? "bg-emerald-500/20" : "bg-red-500/20";
  const pauses = announcement.pauses;
  return (
    <div className="flex min-w-0 flex-col gap-1">
      <div className="flex flex-wrap items-center gap-x-2 text-xs text-muted-foreground">
        <span title={formatTimeAfter(side.created, announcement.start)}>
          {elapsed(announcement.start)}
          {announcement.end !== null && `–${elapsed(announcement.end)}`}
        </span>
        <span className={cn(announcement.result === "cancelled" && "text-red-700 dark:text-red-400")}>{resultText(announcement, remote)}</span>
      </div>
      <div
        className={cn(
          "overflow-x-auto rounded-md border bg-muted/40 p-2 text-xs leading-5",
          tone === "removed" && "border-red-500/40 bg-red-500/5",
          tone === "added" && "border-emerald-500/40 bg-emerald-500/5",
        )}
      >
        {announcement.title !== null && <div className={cn("font-medium", changes?.title && mark)}>{announcement.title}</div>}
        {announcement.sounds.map((sound, i) => {
          const pause = pauses?.[i];
          return (
            <div key={i} className={cn("font-mono whitespace-pre", changed?.has(i) && mark)}>
              {sound}
              {pause && (pause.beforeMs !== 0 || pause.afterMs !== 0) && (
                <span className="text-muted-foreground"> {t("compare.pause", { before: pause.beforeMs, after: pause.afterMs })}</span>
              )}
            </div>
          );
        })}
        {announcement.value !== null && <div className={cn(changes?.value && mark)}>{t("aksignal.audio.value", { value: announcement.value })}</div>}
        {announcement.circuit !== null && (
          <div className={cn("text-muted-foreground", changes?.circuit && mark)}>{t("remoteaudio.circuit", { circuit: announcement.circuit })}</div>
        )}
      </div>
    </div>
  );
}

/** Postupnost hlaseni jedneho kanala alebo fronty v oboch zaznamoch. */
export function AnnouncementSection({ sequence, a, b }: { sequence: AnnouncementComparisonDto; a: RecordingSideDto; b: RecordingSideDto }) {
  const [open, setOpen] = useState(sequence.result !== "same");
  const [expanded, setExpanded] = useState<Set<number>>(new Set());
  const groups = useMemo(() => groupSteps<AnnouncementStepDto>(sequence.steps), [sequence.steps]);
  const remote = sequence.queue !== null;

  return (
    <Card className="gap-3">
      <CardHeader>
        <button type="button" className="flex w-full items-center gap-2 text-left" onClick={() => setOpen(!open)} aria-expanded={open}>
          {open ? <ChevronDown className="size-4 shrink-0" /> : <ChevronRight className="size-4 shrink-0" />}
          <CardTitle className="min-w-0 truncate">{sequence.name || (remote ? t("remoteaudio.unnamed") : t("compare.device", { id: sequence.id }))}</CardTitle>
          <span className="text-sm">{streamLabel(sequence)}</span>
          <span className="text-sm text-muted-foreground">{sequence.id}</span>
          <StatusBadge tone={RESULT_TONES[sequence.result]}>{t(`compare.result.${sequence.result}`)}</StatusBadge>
          <span className="ml-auto text-xs text-muted-foreground">{t("compare.announcements.count", { a: sequence.countA, b: sequence.countB })}</span>
        </button>
      </CardHeader>
      {open && (
        <CardContent className="flex flex-col gap-3">
          {groups.map((group, g) => {
            if (group.kind === "same") {
              const first = group.steps[0];
              const last = group.steps[group.steps.length - 1];
              const isOpen = expanded.has(g);
              return (
                <div key={g} className="flex flex-col gap-2">
                  <button
                    type="button"
                    className="flex items-center gap-2 text-left text-xs text-muted-foreground hover:text-foreground"
                    onClick={() => setExpanded((s) => new Set(s.has(g) ? [...s].filter((x) => x !== g) : [...s, g]))}
                  >
                    {isOpen ? <ChevronDown className="size-3.5" /> : <ChevronRight className="size-3.5" />}
                    {t("compare.announcements.sameRun", {
                      count: group.steps.length,
                      a: elapsedSpan(first.a!.start, last.a!.start),
                      b: elapsedSpan(first.b!.start, last.b!.start),
                    })}
                  </button>
                  {isOpen &&
                    group.steps.map((step, i) => (
                      <div key={i} className="grid gap-3 md:grid-cols-2">
                        <AnnouncementCell announcement={step.a} side={a} remote={remote} />
                        <AnnouncementCell announcement={step.b} side={b} remote={remote} />
                      </div>
                    ))}
                </div>
              );
            }
            const step = group.step;
            const changes = announcementChanges(step.a, step.b);
            return (
              <div key={g} className="grid gap-3 md:grid-cols-2">
                <AnnouncementCell announcement={step.a} side={a} remote={remote} changes={changes} tone="removed" />
                <AnnouncementCell announcement={step.b} side={b} remote={remote} changes={changes} tone="added" />
              </div>
            );
          })}
        </CardContent>
      )}
    </Card>
  );
}
