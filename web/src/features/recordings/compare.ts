// Porovnanie zaznamov: casy od zaciatku zaznamu, zoskupenie rovnakych krokov a odlisnosti zmeneneho hlasenia.
import type { BoardDifference, ComparisonStepDto, ComparisonStepKind, RecordedAnnouncementDto } from "@/api";
import type { Tone } from "@/components/common/status-badge";

/** Farba stitku vysledku tabule alebo postupnosti hlaseni. */
export const RESULT_TONES: Record<BoardDifference, Tone> = { same: "ok", different: "bad", onlyA: "wait", onlyB: "wait" };

/** Cas od zaciatku zaznamu: 4:05 alebo 1:02:03. */
export function elapsed(seconds: number): string {
  const total = Math.floor(seconds);
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = String(total % 60).padStart(2, "0");
  return h > 0 ? `${h}:${String(m).padStart(2, "0")}:${s}` : `${m}:${s}`;
}

/** Rozsah casov od zaciatku zaznamu: 0:05–0:09, rovnaky cas len raz. */
export function elapsedSpan(from: number, to: number): string {
  const a = elapsed(from);
  const b = elapsed(to);
  return a === b ? a : `${a}–${b}`;
}

/** Kroky porovnania: rovnake idu za sebou v jednej skupine (zbalenej), ostatne po jednom. */
export type StepGroup<S extends { kind: ComparisonStepKind } = ComparisonStepDto> = { kind: "same"; steps: S[] } | { kind: "diff"; step: S };

export function groupSteps<S extends { kind: ComparisonStepKind }>(steps: S[]): StepGroup<S>[] {
  const groups: StepGroup<S>[] = [];
  for (const step of steps) {
    const last = groups[groups.length - 1];
    if (step.kind === "same" && last?.kind === "same") last.steps.push(step);
    else if (step.kind === "same") groups.push({ kind: "same", steps: [step] });
    else groups.push({ kind: "diff", step });
  }
  return groups;
}

/** Riadky, ktore sa v dvojici stavov lisia (podla poradia riadku). */
export function changedRows(a: string[] | undefined, b: string[] | undefined): Set<number> {
  const changed = new Set<number>();
  const count = Math.max(a?.length ?? 0, b?.length ?? 0);
  for (let i = 0; i < count; i++) if ((a?.[i] ?? "") !== (b?.[i] ?? "")) changed.add(i);
  return changed;
}

/** Nahravka hlasenia s pauzami ako jeden text na porovnanie (bez pauz = pauzy 0, ako na serveri). */
function soundKeys(announcement: RecordedAnnouncementDto | null | undefined): string[] {
  if (!announcement) return [];
  return announcement.sounds.map((sound, i) => {
    const pause = announcement.pauses?.[i];
    return `${sound},${pause?.beforeMs ?? 0},${pause?.afterMs ?? 0}`;
  });
}

/** Co sa v dvojici hlaseni lisi: nahravky mimo najdlhsej spolocnej postupnosti (v A a v B) a dalsie udaje hlasenia. */
export interface AnnouncementChanges {
  a: Set<number>;
  b: Set<number>;
  title: boolean;
  circuit: boolean;
  value: boolean;
}

export function announcementChanges(a: RecordedAnnouncementDto | null | undefined, b: RecordedAnnouncementDto | null | undefined): AnnouncementChanges {
  const x = soundKeys(a);
  const y = soundKeys(b);
  // dlzka najdlhsej spolocnej postupnosti od (i, j) do konca
  const width = y.length + 1;
  const lcs = new Array<number>((x.length + 1) * width).fill(0);
  for (let i = x.length - 1; i >= 0; i--)
    for (let j = y.length - 1; j >= 0; j--)
      lcs[i * width + j] = x[i] === y[j] ? lcs[(i + 1) * width + j + 1] + 1 : Math.max(lcs[(i + 1) * width + j], lcs[i * width + j + 1]);
  const changedA = new Set(x.keys());
  const changedB = new Set(y.keys());
  for (let i = 0, j = 0; i < x.length && j < y.length;) {
    if (x[i] === y[j]) {
      changedA.delete(i++);
      changedB.delete(j++);
    } else if (lcs[(i + 1) * width + j] >= lcs[i * width + j + 1]) i++;
    else j++;
  }
  return {
    a: changedA,
    b: changedB,
    title: (a?.title ?? null) !== (b?.title ?? null),
    circuit: (a?.circuit ?? null) !== (b?.circuit ?? null),
    value: (a?.value ?? null) !== (b?.value ?? null),
  };
}
