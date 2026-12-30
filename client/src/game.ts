import * as signalR from "@microsoft/signalr";

export interface UnitDto {
  id: string;
  name: string;
  side: "Blue" | "Red";
  lat: number;
  lng: number;
}

export class GameConnection {
  private readonly connection: signalR.HubConnection;

  constructor(private readonly gameId: string) {
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl("/hubs/game")
      .withAutomaticReconnect()
      .build();
  }

  onUnitMoved(handler: (unit: UnitDto) => void): void {
    this.connection.on("UnitMoved", handler);
  }

  onStateChange(handler: (state: string) => void): void {
    this.connection.onreconnecting(() => handler("Reconnecting…"));
    this.connection.onreconnected(() => handler(`Connected to game ${this.gameId}`));
    this.connection.onclose(() => handler("Disconnected"));
  }

  /** Connects, joins the game, and returns the units currently on the map. */
  async start(): Promise<UnitDto[]> {
    await this.connection.start();
    return this.connection.invoke<UnitDto[]>("JoinGame", this.gameId);
  }

  moveUnit(unitId: string, lat: number, lng: number): Promise<void> {
    return this.connection.invoke("MoveUnit", this.gameId, unitId, lat, lng);
  }
}
