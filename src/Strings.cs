using System;
using System.Collections.Generic;
using System.Globalization;

namespace Unzipper
{
    /// <summary>Traducciones: cada clave tiene {catalan, español, inglés}.</summary>
    static class L
    {
        public static readonly string[] Codes = { "ca", "es", "en" };
        public static readonly string[] Names = { "Català", "Español", "English" };
        static int idx = 2;

        public static string Current { get { return Codes[idx]; } }

        /// <summary>code = "auto" (idioma de Windows), "ca", "es" o "en".</summary>
        public static void Set(string code)
        {
            if (string.IsNullOrEmpty(code) || code == "auto")
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            idx = Array.IndexOf(Codes, code);
            if (idx < 0) idx = 2;
        }

        public static string T(string key)
        {
            string[] v;
            return S.TryGetValue(key, out v) ? v[idx] : key;
        }

        public static string T(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        static string[] V(string ca, string es, string en) { return new[] { ca, es, en }; }

        static readonly Dictionary<string, string[]> S = new Dictionary<string, string[]>
        {
            // ---- Genérico
            { "ok", V("Accepta", "Aceptar", "OK") },
            { "cancel", V("Cancel·la", "Cancelar", "Cancel") },
            { "yes", V("Sí", "Sí", "Yes") },
            { "no", V("No", "No", "No") },
            { "error.title", V("Error", "Error", "Error") },
            { "error.generic", V("S'ha produït un error:\n{0}", "Se ha producido un error:\n{0}", "An error occurred:\n{0}") },

            // ---- Descompresión
            { "listing", V("Llegint l'arxiu...", "Leyendo el archivo...", "Reading archive...") },
            { "verifying", V("Verificant la contrasenya...", "Verificando la contraseña...", "Verifying password...") },
            { "extracting", V("Descomprimint «{0}»", "Descomprimiendo «{0}»", "Extracting “{0}”") },
            { "pw.title", V("Arxiu protegit amb contrasenya", "Archivo protegido con contraseña", "Password-protected archive") },
            { "pw.prompt", V("Introdueix la contrasenya de «{0}»:", "Introduce la contraseña de «{0}»:", "Enter the password for “{0}”:") },
            { "pw.wrong", V("Contrasenya incorrecta. Torna-ho a provar.", "Contraseña incorrecta. Inténtalo de nuevo.", "Wrong password. Please try again.") },
            { "err.nofile", V("No existeix el fitxer «{0}».", "No existe el archivo «{0}».", "The file “{0}” does not exist.") },
            { "err.no7z", V("No s'ha trobat 7z.exe a:\n{0}", "No se ha encontrado 7z.exe en:\n{0}", "7z.exe was not found at:\n{0}") },
            { "err.extract", V("No s'ha pogut descomprimir «{0}».\n\n{1}", "No se ha podido descomprimir «{0}».\n\n{1}", "Could not extract “{0}”.\n\n{1}") },
            { "done.q", V("S'ha descomprimit correctament.\n\nVols esborrar l'arxiu «{0}»?", "Se ha descomprimido correctamente.\n\n¿Quieres borrar el archivo «{0}»?", "Extraction completed.\n\nDo you want to delete “{0}”?") },
            { "del.yes", V("Esborra'l", "Borrarlo", "Delete it") },
            { "del.no", V("Conserva'l", "Conservarlo", "Keep it") },
            { "del.failed", V("No s'ha pogut esborrar l'arxiu:\n{0}", "No se ha podido borrar el archivo:\n{0}", "Could not delete the archive:\n{0}") },

            // ---- Menú contextual / registro
            { "ctx.compress", V("Unzipper: comprimeix a ZIP", "Unzipper: comprimir a ZIP", "Unzipper: compress to ZIP") },
            { "compressing", V("Comprimint «{0}»", "Comprimiendo «{0}»", "Compressing “{0}”") },
            { "name.title", V("Nom de l'arxiu ZIP", "Nombre del archivo ZIP", "ZIP file name") },
            { "name.prompt", V("Escriu el nom de l'arxiu ZIP:", "Escribe el nombre del archivo ZIP:", "Type the name of the ZIP file:") },
            { "err.compress", V("No s'ha pogut crear el ZIP.\n\n{0}", "No se ha podido crear el ZIP.\n\n{0}", "Could not create the ZIP.\n\n{0}") },
            { "opt.compress", V("Afegeix «comprimeix a ZIP» al menú contextual (fitxers i carpetes)", "Añadir «comprimir a ZIP» al menú contextual (archivos y carpetas)", "Add “compress to ZIP” to the context menu (files and folders)") },
            { "opt.hotkey", V("Dreçera AltGr+Z a l'Explorador: comprimeix la selecció (queda en segon pla)", "Atajo AltGr+Z en el Explorador: comprime la selección (queda en segundo plano)", "AltGr+Z shortcut in File Explorer: compress the selection (runs in the background)") },
            { "tray.tip", V("Unzipper · AltGr+Z comprimeix", "Unzipper · AltGr+Z comprime", "Unzipper · AltGr+Z compresses") },
            { "tray.settings", V("Configuració...", "Configuración...", "Settings...") },
            { "tray.exit", V("Surt", "Salir", "Exit") },
            { "ctx.here", V("Unzipper: descomprimeix aquí", "Unzipper: descomprimir aquí", "Unzipper: extract here") },
            { "ctx.folder", V("Unzipper: descomprimeix a una carpeta", "Unzipper: descomprimir en una carpeta", "Unzipper: extract to a folder") },
            { "progid.desc", V("Arxiu comprimit (Unzipper)", "Archivo comprimido (Unzipper)", "Compressed archive (Unzipper)") },
            { "app.desc", V("Descomprimeix arxius ZIP, RAR i més amb un doble clic.", "Descomprime archivos ZIP, RAR y más con un doble clic.", "Extract ZIP, RAR and more with a double click.") },

            // ---- Configuración
            { "settings.title", V("Unzipper - Configuració", "Unzipper - Configuración", "Unzipper - Settings") },
            { "lang.label", V("Idioma:", "Idioma:", "Language:") },
            { "lang.auto", V("Automàtic (idioma de Windows)", "Automático (idioma de Windows)", "Automatic (Windows language)") },
            { "grp.integration", V("Integració amb Windows", "Integración con Windows", "Windows integration") },
            { "ctx.menu", V("Afegeix «descomprimeix aquí» al menú contextual", "Añadir «descomprimir aquí» al menú contextual", "Add “extract here” to the context menu") },
            { "assoc", V("Obre amb Unzipper en fer doble clic", "Abrir con Unzipper al hacer doble clic", "Open with Unzipper on double click") },
            { "ext.label", V("Tipus d'arxiu:", "Tipos de archivo:", "File types:") },
            { "grp.extract", V("Descompressió", "Descompresión", "Extraction") },
            { "mode.label", V("On descomprimir:", "Dónde descomprimir:", "Extract to:") },
            { "mode.here", V("Directament a la carpeta de l'arxiu", "Directamente en la carpeta del archivo", "Directly into the archive's folder") },
            { "mode.folder", V("A una subcarpeta amb el nom de l'arxiu", "En una subcarpeta con el nombre del archivo", "Into a subfolder named after the archive") },
            { "mode.smart", V("Sempre en carpeta (si l'arxiu ja en té una, no en crea una altra)", "Siempre en carpeta (si el archivo ya trae una, no crea otra)", "Always in a folder (no extra one if the archive already has one)") },
            { "over.label", V("Si el fitxer ja existeix:", "Si el archivo ya existe:", "If a file already exists:") },
            { "over.rename", V("Canvia el nom del nou", "Cambiar el nombre del nuevo", "Rename the new one") },
            { "over.overwrite", V("Sobreescriu", "Sobrescribir", "Overwrite") },
            { "over.skip", V("Omet", "Omitir", "Skip") },
            { "del.label", V("En acabar:", "Al terminar:", "When finished:") },
            { "delm.ask", V("Pregunta si vull esborrar l'arxiu", "Preguntar si quiero borrar el archivo", "Ask whether to delete the archive") },
            { "delm.always", V("Esborra l'arxiu sense preguntar", "Borrar el archivo sin preguntar", "Delete the archive without asking") },
            { "delm.never", V("No esborris l'arxiu mai", "No borrar nunca el archivo", "Never delete the archive") },
            { "recycle", V("Envia a la paperera de reciclatge (recomanat)", "Enviar a la papelera de reciclaje (recomendado)", "Send to the Recycle Bin (recommended)") },
            { "openfolder", V("Entra a la carpeta descomprimida en acabar", "Entrar en la carpeta descomprimida al terminar", "Open the extracted folder when finished") },
            { "save", V("Desa", "Guardar", "Save") },
            { "uninstall", V("Desinstal·la...", "Desinstalar...", "Uninstall...") },
            { "uninstall.q", V("Vols desinstal·lar Unzipper i eliminar les seves entrades de Windows?", "¿Quieres desinstalar Unzipper y eliminar sus entradas de Windows?", "Do you want to uninstall Unzipper and remove its Windows entries?") },
            { "uninstall.done", V("Unzipper s'ha desinstal·lat.", "Unzipper se ha desinstalado.", "Unzipper has been uninstalled.") },
            { "assoc.note", V("Windows no deixa que una aplicació es posi com a predeterminada ella mateixa: l'has de triar tu.\n\nObro la configuració d'aplicacions predeterminades de Windows?",
                              "Windows no permite que una aplicación se ponga como predeterminada por sí misma: debes elegirla tú.\n\n¿Abro la configuración de aplicaciones predeterminadas de Windows?",
                              "Windows does not let an app make itself the default: you have to choose it.\n\nOpen the Windows default apps settings?") },
            { "open.settings", V("Obre la configuració", "Abrir configuración", "Open settings") },
            { "later", V("Ara no", "Ahora no", "Not now") },
            { "about", V("Unzipper {0} · usa 7-Zip (www.7-zip.org)", "Unzipper {0} · usa 7-Zip (www.7-zip.org)", "Unzipper {0} · powered by 7-Zip (www.7-zip.org)") },

            // ---- Instalador
            { "setup.title", V("Instal·lació d'Unzipper", "Instalación de Unzipper", "Unzipper setup") },
            { "setup.intro", V("Unzipper descomprimeix arxius ZIP i RAR amb un doble clic.\nS'instal·larà només per al teu usuari (no cal ser administrador).",
                               "Unzipper descomprime archivos ZIP y RAR con un doble clic.\nSe instalará solo para tu usuario (no hace falta ser administrador).",
                               "Unzipper extracts ZIP and RAR files with a double click.\nIt is installed for your user only (no administrator rights needed).") },
            { "setup.shortcut", V("Crea una drecera al menú Inici", "Crear un acceso directo en el menú Inicio", "Create a Start menu shortcut") },
            { "setup.open", V("Obre la configuració en acabar", "Abrir la configuración al terminar", "Open settings when finished") },
            { "setup.install", V("Instal·la", "Instalar", "Install") },
            { "setup.done", V("Unzipper s'ha instal·lat correctament.", "Unzipper se ha instalado correctamente.", "Unzipper was installed successfully.") },
            { "setup.running", V("No es poden substituir els fitxers: tanca Unzipper i torna-ho a provar.\n\n{0}", "No se pueden reemplazar los archivos: cierra Unzipper e inténtalo de nuevo.\n\n{0}", "The files cannot be replaced: close Unzipper and try again.\n\n{0}") },
        };
    }
}
