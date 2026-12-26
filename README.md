# ShutdownTimer

A small Windows app that turns off or restarts your PC after a set number of hours.

## How to use

1. Run `ShutdownTimer.exe` (no install or admin rights needed).
2. Type how many hours from now to shut down. Decimals work: `1.5` is 1 hour 30 minutes.
3. To restart instead of shutting down, check **Restart instead of shutting down**.
4. Click **Schedule Shutdown** (or **Schedule Restart**) and confirm.

To stop it, click **Cancel Shutdown** or **Cancel Restart** (or enter `0`). Scheduling again replaces the old time.

When you open the app, it shows any shutdown or restart that is already scheduled and when it will happen. If it was set by another program, the app says one is scheduled but can't show the time.

> Windows force closes all open apps at shutdown or restart, so save your work.

## Build it yourself

Run `ShutdownTimer-Build.bat`. It uses the .NET Framework compiler that comes with Windows, so there's nothing to install.

## License

MIT
