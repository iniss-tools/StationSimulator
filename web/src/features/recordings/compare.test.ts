import { expect, test } from "bun:test";
import type { AnnouncementStepDto, RecordedAnnouncementDto } from "@/api";
import { announcementChanges, elapsed, elapsedSpan, groupSteps } from "./compare";

const announcement = (sounds: string[], patch: Partial<RecordedAnnouncementDto> = {}): RecordedAnnouncementDto => ({
  start: 0,
  end: 2,
  result: "completed",
  sounds,
  pauses: null,
  title: null,
  circuit: null,
  value: null,
  ...patch,
});

test("cas od zaciatku zaznamu", () => {
  expect(elapsed(65.9)).toBe("1:05");
  expect(elapsed(3723)).toBe("1:02:03");
  expect(elapsedSpan(5.2, 9.8)).toBe("0:05–0:09");
  expect(elapsedSpan(10.1, 10.7)).toBe("0:10");
});

test("rovnake kroky hlaseni za sebou su jedna skupina", () => {
  const step = (kind: AnnouncementStepDto["kind"]): AnnouncementStepDto => ({ kind, a: announcement(["a"]), b: announcement(["a"]) });
  const groups = groupSteps([step("same"), step("same"), step("changed"), step("same")]);
  expect(groups.map((g) => (g.kind === "same" ? g.steps.length : g.kind))).toEqual([2, "diff", 1]);
});

test("odlisne nahravky podla najdlhsej spolocnej postupnosti", () => {
  // vlozena nahravka neposunie zvyraznenie ostatnych
  const changes = announcementChanges(announcement(["gong", "vlak", "kolaj"]), announcement(["gong", "mesto", "vlak", "kolaj"]));
  expect([...changes.a]).toEqual([]);
  expect([...changes.b]).toEqual([1]);
  expect([changes.title, changes.circuit, changes.value]).toEqual([false, false, false]);
});

test("ina pauza je ina nahravka, bez pauz = pauzy 0", () => {
  const plain = announcement(["a", "b"]);
  const zeros = announcement(["a", "b"], {
    pauses: [
      { beforeMs: 0, afterMs: 0 },
      { beforeMs: 0, afterMs: 0 },
    ],
  });
  expect(announcementChanges(plain, zeros).a.size).toBe(0);
  const longer = announcement(["a", "b"], {
    pauses: [
      { beforeMs: 0, afterMs: 0 },
      { beforeMs: 0, afterMs: 500 },
    ],
    title: "Os 1",
  });
  const changes = announcementChanges(plain, longer);
  expect([...changes.a, ...changes.b]).toEqual([1, 1]);
  expect(changes.title).toBe(true);
});

test("pridane hlasenie: vsetky nahravky v B su odlisne", () => {
  const changes = announcementChanges(null, announcement(["a", "b"], { value: 2 }));
  expect([...changes.b]).toEqual([0, 1]);
  expect(changes.value).toBe(true);
});
