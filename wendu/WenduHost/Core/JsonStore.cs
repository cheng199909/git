using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace WenduHost
{
    public sealed class t_Settings
    {
        public int Baud { get; set; } = 115200;
        public string Addr { get; set; } = "01";
        public string Model { get; set; } = "PT100";
        public bool UseStream { get; set; }
        public bool Rts { get; set; }
    }

    public sealed class t_PortSave
    {
        public string Port { get; set; } = "";
        public string Addr { get; set; } = "01";
        public string Model { get; set; } = "PT100";
        public int Baud { get; set; } = 115200;
        public string Color { get; set; } = "#00789C";
    }

    public sealed class JsonStore
    {
        readonly JsonSerializerOptions _opt = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public string Folder
        {
            get
            {
                string dir;
                dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WenduHost");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        string PortsPath { get { return Path.Combine(Folder, "ports.json"); } }
        string RecordsPath { get { return Path.Combine(Folder, "corr_records.json"); } }
        string SettingsPath { get { return Path.Combine(Folder, "settings.json"); } }

        public List<t_PortSave> LoadPorts()
        {
            return Read(PortsPath, new List<t_PortSave>());
        }

        public void SavePorts(List<t_PortSave> rows)
        {
            Write(PortsPath, rows);
        }

        public List<CorrRecord> LoadRecords()
        {
            return Read(RecordsPath, new List<CorrRecord>());
        }

        public void SaveRecords(List<CorrRecord> rows)
        {
            Write(RecordsPath, rows);
        }

        public t_Settings LoadSettings()
        {
            return Read(SettingsPath, new t_Settings());
        }

        public void SaveSettings(t_Settings s)
        {
            Write(SettingsPath, s);
        }

        T Read<T>(string path, T fallback)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return fallback;
                }
                return JsonSerializer.Deserialize<T>(File.ReadAllText(path), _opt) ?? fallback;
            }
            catch
            {
                return fallback;
            }
        }

        void Write<T>(string path, T value)
        {
            string tmp;
            string json;
            tmp = path + ".tmp";
            json = JsonSerializer.Serialize(value, _opt);
            File.WriteAllText(tmp, json);
            File.Move(tmp, path, true);
        }
    }
}
