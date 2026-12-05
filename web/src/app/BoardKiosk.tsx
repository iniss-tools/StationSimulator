// Tabula alebo vsetky tabule bez ovladania (#/view/<id>, #/wall, #/wall?station=<cislo> = tabule jednej stanice)
// - pre televizor, tablet, druhu obrazovku.
import { useConnection, useSimulatorState } from "@/api";
import { BoardView } from "@/features/boards/BoardView";
import { stationName } from "@/lib/stations";
import { cn } from "@/lib/utils";
import { t } from "@/i18n";
import { KioskControls } from "./KioskControls";
import { toggleFullscreen, useKiosk } from "./kiosk";

interface BoardKioskProps {
  boardId: string | null;
  /** Len zariadenia stanice (pri vsetkych tabuliach); null = vsetky. */
  station?: number | null;
}

export function BoardKiosk({ boardId, station = null }: BoardKioskProps) {
  const live = useSimulatorState();
  const { connected } = useConnection();
  const boards = boardId ? live.boards.filter((b) => b.id === boardId) : live.boards.filter((b) => station === null || b.stations.includes(station));
  const board = boardId ? boards[0] : undefined;
  const view = boardId ? `/view/${boardId}` : station === null ? "/wall" : `/wall?station=${station}`;
  const name = board ? board.name || board.id : station === null ? t("nav.wall") : stationName(live.stations, station);
  const active = useKiosk(view, name);
  return (
    <div
      className={cn(boardId ? "h-dvh bg-black" : "flex min-h-dvh flex-col gap-[2vh] bg-black px-[2vw] py-[2vh]", !active && "cursor-none")}
      onDoubleClick={toggleFullscreen}
    >
      {boards.map((b) => (
        <BoardView key={b.id} board={b} fit={boardId ? "contain" : "width"} className={boardId ? "h-dvh" : undefined} />
      ))}
      {!connected && <div className="fixed bottom-3 left-3 text-[13px] text-[#ffb000]">{t("server.offline")}</div>}
      <KioskControls visible={active} />
    </div>
  );
}
