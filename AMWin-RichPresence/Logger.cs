using DiscordRPC.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;

namespace AMWin_RichPresence {
    internal class Logger : ILogger {

        string? logFile;
        string? lastMsg;
        int msgRepeatCount = 0;

        public Logger() {
            var date = DateTime.Now.ToString("yyyy-MM-dd");

            if (!Directory.Exists(Constants.AppDataFolder)) {
                Directory.CreateDirectory(Constants.AppDataFolder);
            }

            // delete old logs
            var logFiles = Directory.GetFiles(Constants.AppDataFolder).Where(f => f.EndsWith(".log"));
            if (logFiles.Count() > Constants.MaxLogFiles) {
                File.Delete(logFiles.Order().First());
            }

            // open new log file
            logFile = Path.Combine(Constants.AppDataFolder, $"{date}.log");
        }

        ~Logger() {
            FlushLog();
        }

        public void Log(string msg) {
            if (msg == lastMsg) {
                msgRepeatCount++;
            } else {
                FlushLog();
                lastMsg = msg;
                WriteLog(msg);
            }
        }

        private void WriteLog(string msg) {
            if (logFile == null) {
                return;
            }

            var newMsg = $"[{DateTime.Now.ToString("HH:mm:ss")}] {msg}";
#if DEBUG
            System.Diagnostics.Trace.WriteLine(newMsg);
#endif
            try {
                File.AppendAllText(logFile, $"{newMsg}\n");
            } catch (Exception ex) {
                System.Diagnostics.Trace.WriteLine($"Could not write to log file: {ex}");
            }
        }

        private void FlushLog() {
            if (msgRepeatCount > 0) {
                WriteLog($"Previous message repeated {msgRepeatCount} times");
                msgRepeatCount = 0;
            }
        }

        public LogLevel Level { get { return LogLevel.Error; } set { } }


        public void Trace(string message, params object[] args) {
            //Log($"[RPC-TRACE] {string.Format(message, args)}");
        }

        public void Info(string message, params object[] args) {
            //Log($"[RPC-INFO] {string.Format(message, args)}");
        }

        public void Warning(string message, params object[] args) {
            //Log($"[RPC-WARN] {string.Format(message, args)}");
        }

        // DiscordRichPresence 1.6.1 throws while reading Discord's answer when a status has no small picture (every player
        // but Apple Music). The status is already set by then, so those three lines are dropped, noted once. (Homulily Desktop)
        private readonly System.Collections.Generic.List<string> heldErrors = new();
        private bool knownErrorNoted;

        public void Error(string message, params object[] args) {
            var text = args.Length == 0 ? message : string.Format(message, args);
            if (text.StartsWith("Unhandled Exception while processing event: System.NullReferenceException")) {
                WriteHeld();
                heldErrors.Add(text);
                return;
            }
            if (heldErrors.Count > 0) {
                if (text.Contains("DiscordRPC.Assets.Merge")) {
                    heldErrors.Clear();
                    if (!knownErrorNoted) Log("Discord's answer to a status could not be read (a known fault in the Discord library, harmless). Not logged again.");
                    knownErrorNoted = true;
                    return;
                }
                if (text.StartsWith("Object reference not set")) {
                    heldErrors.Add(text);
                    return;
                }
                WriteHeld();
            }
            Log($"[RPC-ERROR] {text}");
        }

        private void WriteHeld() {
            foreach (var held in heldErrors) Log($"[RPC-ERROR] {held}");
            heldErrors.Clear();
        }
    }
}
