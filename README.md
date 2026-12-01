# Unzipper

**Català · [Español](#español) · [English](#english)**

---

## Català

**Unzipper** és una aplicació per a Windows que descomprimeix arxius **ZIP i RAR** (i també 7z, tar, cab, iso) amb un doble clic, a la mateixa carpeta on són, i després et pregunta si vols esborrar l'arxiu comprimit.

### Característiques
- Doble clic → descomprimeix a la mateixa carpeta; en acabar pregunta si vols esborrar l'arxiu (per defecte a la paperera de reciclatge).
- Per defecte crea sempre una carpeta amb el nom de l'arxiu (`Arxiu.zip` → `Arxiu\`) i **hi entra** en acabar; si l'arxiu ja conté una única carpeta arrel, no n'afegeix una altra.
- Entrades al menú contextual: *Unzipper: descomprimeix aquí* i *a una carpeta*.
- **Comprimir a ZIP** (compressió mitjana) des del menú contextual de fitxers i carpetes. Si en selecciones diversos, et demana el nom.
- **Dreçera AltGr+Z** a l'Explorador de fitxers: comprimeix la selecció a un ZIP (un procés petit a la safata del sistema; es pot desactivar a la configuració).
- Multillenguatge: **català, castellà i anglès** (automàtic segons Windows o a triar).
- Instal·lació fàcil: un sol `Unzipper-Setup.exe`, sense permisos d'administrador.
- Si obres el programa directament, pots configurar: idioma, associació d'arxius, menú contextual, on descomprimir (carpeta / subcarpeta / intel·ligent), què fer si el fitxer ja existeix, esborrar l'arxiu (preguntar / sempre / mai) i **entrar a la carpeta descomprimida en acabar** (opcional).
- Arxius amb **contrasenya**: la demana i la comprova abans d'extreure.
- Usa [7-Zip](https://www.7-zip.org) (open source) com a motor.

### Instal·lació
1. Descarrega `Unzipper-Setup.exe` (a *Releases*) i executa'l.
2. Tria les opcions (menú contextual, associació de .zip/.rar, drecera) i prem **Instal·la**.
3. Windows 10/11 no permet que una aplicació es posi com a predeterminada ella mateixa: l'instal·lador ofereix obrir *Configuració > Aplicacions predeterminades* perquè triïs Unzipper per a `.zip` i `.rar` (només un cop).

Instal·lació silenciosa: `Unzipper-Setup.exe /S`. Desinstal·lar: *Configuració > Aplicacions* o el botó *Desinstal·la* d'Unzipper.

---

## Español

**Unzipper** es una aplicación para Windows que descomprime archivos **ZIP y RAR** (y también 7z, tar, cab, iso) con un doble clic, en la misma carpeta donde están, y después te pregunta si quieres borrar el archivo comprimido.

### Características
- Doble clic → descomprime en la misma carpeta; al terminar pregunta si quieres borrar el archivo (por defecto va a la papelera de reciclaje).
- Por defecto crea siempre una carpeta con el nombre del archivo (`Archivo.zip` → `Archivo\`) y **entra en ella** al terminar; si el archivo ya contiene una única carpeta raíz, no añade otra.
- Entradas en el menú contextual: *Unzipper: descomprimir aquí* y *en una carpeta*.
- **Comprimir a ZIP** (compresión media) desde el menú contextual de archivos y carpetas. Si seleccionas varios, pide el nombre.
- **Atajo AltGr+Z** en el Explorador de archivos: comprime la selección a un ZIP (un proceso pequeño en la bandeja del sistema; se puede desactivar en la configuración).
- Multilenguaje: **catalán, español e inglés** (automático según Windows o a elegir).
- Instalación fácil: un único `Unzipper-Setup.exe`, sin permisos de administrador.
- Si abres el programa directamente, puedes configurar: idioma, asociación de archivos, menú contextual, dónde descomprimir (carpeta / subcarpeta / inteligente), qué hacer si el archivo ya existe, borrar el archivo (preguntar / siempre / nunca) y **entrar en la carpeta descomprimida al terminar** (opcional).
- Archivos con **contraseña**: la pide y la comprueba antes de extraer.
- Usa [7-Zip](https://www.7-zip.org) (código abierto) como motor.

### Instalación
1. Descarga `Unzipper-Setup.exe` (en *Releases*) y ejecútalo.
2. Elige las opciones (menú contextual, asociación de .zip/.rar, acceso directo) y pulsa **Instalar**.
3. Windows 10/11 no permite que una aplicación se ponga como predeterminada por sí misma: el instalador ofrece abrir *Configuración > Aplicaciones predeterminadas* para que elijas Unzipper para `.zip` y `.rar` (solo una vez).

Instalación silenciosa: `Unzipper-Setup.exe /S`. Desinstalar: *Configuración > Aplicaciones* o el botón *Desinstalar* de Unzipper.

---

## English

**Unzipper** is a Windows app that extracts **ZIP and RAR** files (plus 7z, tar, cab, iso) with a double click, right in the folder they are in, and then asks whether you want to delete the archive.

### Features
- Double click → extracts in place; when done it asks whether to delete the archive (sent to the Recycle Bin by default).
- By default it always extracts into a folder named after the archive (`Archive.zip` → `Archive\`) and **opens it** when done; if the archive already contains a single root folder, no extra one is created.
- Context menu entries: *Unzipper: extract here* and *extract to a folder*.
- **Compress to ZIP** (medium compression) from the context menu of files and folders. With several items selected it asks for the name.
- **AltGr+Z shortcut** in File Explorer: compresses the selection into a ZIP (a small tray process; can be turned off in the settings).
- Multilingual: **Catalan, Spanish and English** (automatic from Windows, or your choice).
- Easy install: a single `Unzipper-Setup.exe`, no administrator rights needed.
- Open the program directly to configure: language, file associations, context menu, where to extract (folder / subfolder / smart), what to do if a file exists, delete the archive (ask / always / never) and **open the extracted folder when finished** (optional).
- **Password-protected** archives: asks for the password and verifies it before extracting.
- Powered by [7-Zip](https://www.7-zip.org) (open source).

### Installation
1. Download `Unzipper-Setup.exe` (from *Releases*) and run it.
2. Pick the options (context menu, .zip/.rar association, shortcut) and click **Install**.
3. Windows 10/11 does not let an app make itself the default: the installer offers to open *Settings > Default apps* so you can choose Unzipper for `.zip` and `.rar` (one time only).

Silent install: `Unzipper-Setup.exe /S`. Uninstall: *Settings > Apps* or Unzipper's *Uninstall* button.

---

## Uso avanzado / Advanced

```
Unzipper.exe [/here | /folder] "archivo.zip"
```
En Windows 11 las entradas del menú contextual salen en *Mostrar más opciones* / *Show more options*.

## Compilar / Build

Solo requiere Windows (usa el compilador de .NET Framework incluido) / Windows only (uses the built-in .NET Framework compiler):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Genera / produces `dist\Unzipper-Setup.exe` y la versión portable `dist\app\`.

## Licencia / License

MIT. Incluye / bundles [7-Zip](https://www.7-zip.org) (GNU LGPL + unRAR restriction) in `third_party/7zip`.
