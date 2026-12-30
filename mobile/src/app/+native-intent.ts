/** The page behind the QR code of another device opens salahtimes://sync?code=CODE. */
export function redirectSystemPath({ path }: { path: string; initial: boolean }) {
  const code = /^salahtimes:\/{2,3}sync\/?\?(?:[^#]*&)?code=([0-9a-z-]+)/i.exec(path)?.[1];
  return code ? `/cilesimet/sinkronizimi?code=${code}&at=${Date.now()}` : path;
}
