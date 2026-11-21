
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityCommander.Common;
using UnityCommander.Common.State;
using UnityCommander.Services.Interfaces.Bootstrap;

namespace UnityCommander.Services.Bootstrap
{
    public class SessionService : ISessionService
    {
        private readonly string FileName = "session.json";

        public SessionService(UnityCommanderPath commanderPath)
        {
            FileName = Path.Combine(commanderPath.DataDirectory, "session.json");
        }

        public AppSessionState Load()
        {
            if (!File.Exists(FileName))
                return SessionDefaults.Create();

            var json = File.ReadAllText(FileName);

            if (string.IsNullOrWhiteSpace(json))
                return SessionDefaults.Create();

            var state = JsonSerializer.Deserialize<AppSessionState>(json);

            return state ?? SessionDefaults.Create();
        }

        public void Save(AppSessionState state)
        {
            if (state?.Panels == null ||
                !state.Panels.Any(panel =>
                    panel.Tabs != null && panel.Tabs.Count > 0))
                return;

            var json = JsonSerializer.Serialize(state);

            var directory = Path.GetDirectoryName(FileName)!;
            Directory.CreateDirectory(directory);

            var tempFile = FileName + ".tmp";

            File.WriteAllText(tempFile, json);

            File.Move(tempFile, FileName, true);
        }
    }
}
