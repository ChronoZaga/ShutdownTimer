# ShutdownTimer

A small Windows app that turns your PC off after a set number of hours.

## How to use

1. Run `ShutdownTimer.exe` (no install or admin rights needed).
2. Type how many hours from now to shut down. Decimals work: `1.5` is 1 hour 30 minutes.
3. Click **Schedule Shutdown** and confirm.

To stop it, click **Cancel Shutdown** (or enter `0`). Scheduling again replaces the old time.

When you open the app, it shows any shutdown that is already scheduled and when it will happen. If the shutdown was set by another program, the app says one is scheduled but can't show the time.

> Windows closes all open apps at shutdown, so save your work first.

## Build it yourself

Run `ShutdownTimer-Build.bat`. It uses the .NET Framework compiler that comes with Windows, so there's nothing to install.

## License

MIT
