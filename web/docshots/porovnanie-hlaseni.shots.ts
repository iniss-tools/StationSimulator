// Snimka clanku Porovnanie zaznamov: hlasenia rozhlasu vzdialeneho INISSu v dvoch zaznamoch (pred zmenou skriptu
// hlaseni a po nej). Linku a zaznamy si subor zalozi sam a na konci ich odstrani - ostatne snimky sa nemenia.
import { connect, createServer, type Socket } from "node:net";
import { expect, request, test } from "@playwright/test";
import { API_HEADERS, remoteQueueMessage } from "../e2e/helpers";
import type { RecorderStatusDto } from "../src/api/generated/types.gen";
import { open, shot, THEMES } from "./shoot";
import { DOCSHOTS_SERVER } from "./server";

const LINE = { number: 9, name: "Vzdialený INISS – podchod" };

/** Hlasenie: nahravky bez pauz okrem poslednej a titulok. */
interface Report {
  sounds: string[];
  title: string;
}

const report = (title: string, ...sounds: string[]): Report => ({ title, sounds });

/** Hlasenia zaznamu A; v zazname B ide R 612 z inej kolaje a na konci pribudne upozornenie. */
const BEFORE = [
  report("Os 3412 Lipovec", "SK/Gong/gong1", "SK/VlakNum/3412", "SK/Kolaj/1"),
  report("R 612 Bratislava", "SK/Gong/gong1", "SK/VlakNum/612", "SK/Kolaj/2"),
  report("Os 3414 Lipovec", "SK/Gong/gong1", "SK/VlakNum/3414", "SK/Kolaj/1"),
];
const AFTER = [BEFORE[0], report("R 612 Bratislava", "SK/Gong/gong1", "SK/VlakNum/612", "SK/Kolaj/3"), BEFORE[2]];

/** Dlzka nahravky v simulatore bez banky zvukov [ms]. */
const SOUND_MS = 1500;

const pause = (ms: number) => new Promise((r) => setTimeout(r, ms));
const recordings: string[] = [];
let socket: Socket | undefined;

function free(port: number): Promise<boolean> {
  return new Promise((resolve) => {
    const probe = createServer();
    probe.once("error", () => resolve(false));
    probe.listen(port, "0.0.0.0", () => probe.close(() => resolve(true)));
  });
}

test.beforeAll(async () => {
  test.setTimeout(120_000);
  const api = await request.newContext({ baseURL: DOCSHOTS_SERVER.url, extraHTTPHeaders: API_HEADERS });
  const port = (await free(47000 + LINE.number)) ? 47000 + LINE.number : 48000 + LINE.number;
  const line = await api.put(`/api/lines/${LINE.number}`, {
    data: {
      number: LINE.number,
      tableClass: 128,
      endpoint: `TCP://0.0.0.0:${port}`,
      name: LINE.name,
      mode: "display",
      autoLearn: true,
      manufacturer: "ELEN",
      mirror: null,
    },
  });
  if (!line.ok()) throw new Error(`Linka ${LINE.number}: ${await line.text()}`);
  // linka zacne pocuvat
  await pause(1500);

  socket = connect(port, "127.0.0.1");
  await new Promise<void>((resolve, reject) => socket!.once("connect", resolve).once("error", reject));
  let replies = 0;
  socket.on("data", (data: Buffer) => (replies += data.length));
  let seq = 1;
  const send = async (frame: number[]) => {
    const before = replies;
    socket!.write(Buffer.from(frame));
    for (let i = 0; i < 50 && replies === before; i++) await pause(20);
  };

  // riadiaci INISS: zoznam, prevzatie, kym hra kazdu sekundu "pokracovat", po dohrati dotaz bez neho
  const announce = async ({ sounds, title }: Report) => {
    await send(remoteQueueMessage(seq++, 0, sounds.map((s) => `${s},0,0`).join(","), title));
    for (let waited = 0; waited <= sounds.length * SOUND_MS; waited += 1000) {
      await send(remoteQueueMessage(seq++, 1));
      await pause(1000);
    }
    await send(remoteQueueMessage(seq++, 0));
  };

  for (const [note, reports] of [
    ["Pred zmenou skriptu hlásení", BEFORE],
    ["Po zmene skriptu hlásení", AFTER],
  ] as const) {
    const started = await api.post("/api/recordings/start", { data: { note } });
    if (!started.ok()) throw new Error(`Zaznam: ${await started.text()}`);
    recordings.push(((await started.json()) as RecorderStatusDto).name!);
    for (const r of reports) await announce(r);
    await api.post("/api/recordings/stop");
  }
  await api.dispose();
});

test.afterAll(async () => {
  socket?.destroy();
  const api = await request.newContext({ baseURL: DOCSHOTS_SERVER.url, extraHTTPHeaders: API_HEADERS });
  for (const name of recordings) await api.delete(`/api/recordings/${encodeURIComponent(name)}`);
  await api.delete(`/api/lines/${LINE.number}`);
  await api.dispose();
});

for (const theme of THEMES) {
  test(`porovnanie hlaseni (${theme})`, async ({ page }) => {
    const [a, b] = recordings;
    await open(page, `/recordings/compare?a=${encodeURIComponent(a)}&b=${encodeURIComponent(b)}`, theme);
    const section = page.getByRole("region", { name: "Hlásenia" });
    await expect(section.getByText("SK/Kolaj/3")).toBeVisible({ timeout: 30_000 });
    await shot(page, "porovnanie-zaznamov/hlasenia", theme, { target: section });
  });
}
