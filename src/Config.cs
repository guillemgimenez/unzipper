using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Unzipper
{
    static class App
    {
        public const string Name = "Unzipper";
        public const string Version = "1.0.0";
        public const string RepoUrl = "https://github.com/guillemgimenez/unzipper";
        public const string RegKey = @"Software\Unzipper";

        /// <summary>Extensiones que 7-Zip sabe descomprimir y que Unzipper puede gestionar.</summary>
        public static readonly string[] AllExtensions = { ".zip", ".rar", ".7z", ".tar", ".cab", ".iso" };
        public static readonly string[] DefaultExtensions = { ".zip", ".rar" };
    }

    /// <summary>Configuración del usuario (HKCU\Software\Unzipper).</summary>
    class Cfg
    {
        public string Language = "auto";      // auto | ca | es | en
        public string Mode = "smart";          // here | folder | smart
        public string Overwrite = "rename";   // rename | overwrite | skip
        public string DeleteMode = "ask";     // ask | always | never
        public bool Recycle = true;
        public bool OpenFolder = true;
        public bool ContextMenu = true;
        public bool Associate = true;
        public bool CompressMenu = true;
        public bool Hotkey = true;
        public List<string> Extensions = new List<string>(App.DefaultExtensions);

        public static Cfg Load()
        {
            Cfg c = new Cfg();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(App.RegKey))
                {
                    if (k == null) return c;
                    c.Language = Str(k, "Language", c.Language);
                    c.Mode = Str(k, "Mode", c.Mode);
                    c.Overwrite = Str(k, "Overwrite", c.Overwrite);
                    c.DeleteMode = Str(k, "DeleteMode", c.DeleteMode);
                    c.Recycle = Bool(k, "Recycle", c.Recycle);
                    c.OpenFolder = Bool(k, "OpenFolder", c.OpenFolder);
                    c.ContextMenu = Bool(k, "ContextMenu", c.ContextMenu);
                    c.Associate = Bool(k, "Associate", c.Associate);
                    c.CompressMenu = Bool(k, "CompressMenu", c.CompressMenu);
                    c.Hotkey = Bool(k, "Hotkey", c.Hotkey);
                    string ext = Str(k, "Extensions", null);
                    if (ext != null)
                    {
                        c.Extensions = new List<string>();
                        foreach (string e in ext.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                            c.Extensions.Add(e.Trim().ToLowerInvariant());
                    }
                }
            }
            catch { }
            return c;
        }

        public void Save()
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(App.RegKey))
            {
                k.SetValue("Language", Language);
                k.SetValue("Mode", Mode);
                k.SetValue("Overwrite", Overwrite);
                k.SetValue("DeleteMode", DeleteMode);
                k.SetValue("Recycle", Recycle ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("OpenFolder", OpenFolder ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("ContextMenu", ContextMenu ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("Associate", Associate ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("CompressMenu", CompressMenu ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("Hotkey", Hotkey ? 1 : 0, RegistryValueKind.DWord);
                k.SetValue("Extensions", string.Join(",", Extensions.ToArray()));
            }
        }

        static string Str(RegistryKey k, string name, string def)
        {
            object v = k.GetValue(name);
            return v == null ? def : v.ToString();
        }

        static bool Bool(RegistryKey k, string name, bool def)
        {
            object v = k.GetValue(name);
            if (v == null) return def;
            return v.ToString() != "0";
        }
    }
}
