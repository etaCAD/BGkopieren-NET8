using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;
using Inventor;

namespace BGkopierenC
{
   internal class Settings
   {
      // merkt sich die Einstellungen aus der ini

      internal static string UrsprungProp { get; private set; } = "";  // iProperty das den Pfad der ursprünglichen Quelle enthält
      internal static string ZusatzProp { get; private set; } = "";    // iProperty das eine zusätzliche Spalte in der Liste anzeigt
      internal static bool ZeichnungsSuche { get; private set; } = false; // Sucht im ganzen Arbeitsbereich nach den Zeichnungen
      internal static string PfadBaugruppe { get; private set; } = "";
      internal static string PfadBauTeil { get; private set; } = "";
      internal static string PfadCC { get; private set; } = "";
      internal static string PfadBibliothek { get; private set; } = "";
      //internal static string[] SubPfade { get; private set; } = new string[] { };
      internal static List<string> SubPfade { get; private set; } = new List<string>();
      internal static List<MusterDefinition> MusterDefs { get; private set; } = new List<MusterDefinition>();
      internal static List<string> ZusatzProps { get; private set; } = new List<string>();
      internal static string FixPatternAsm { get; private set; } = "";
      internal static string FixPatternPart { get; private set; } = "";
      internal static bool Trennen { get; set; } = true;  // aktiviert die Funktion Trennen/Separieren -> während der Entwicklung, ist jetzt aber immer aktiviert
      internal static int CleanUp { get; set; } = 5;  // Anzahl der Durchläufe zum Schleißen der unsichtbaren Dateien
      internal static string ExplorerPfadBauGruppe { get; set; } = "";  // Unterordner Baugruppen für Explorer bei OrdnerStruktur beibehalten, relativ zum Hauptpfad
      internal static string ExplorerPfadBauTeil { get; set; } = "";  // Unterordner Bauteile für Explorer bei OrdnerStruktur beibehalten, relativ zum Hauptpfad
      internal static bool ExplorerAutoClose { get; set; } = true;  // schließt die ExplorerFenster automatisch 
      internal static int ExplorerWarteZeit { get; set; } = 1500;  // maximale WarteZeit bis ExplorerFenster geöffnet ist
      internal static bool SkipUnresolvedMessage { get; set; } = false;

      internal static void Initialisieren()
      {
         try
         {
            string temp = null;
            temp = Globals.iniMgr.GetValue("KOPIEREN", "UrsprungProperty");
            if (!string.IsNullOrEmpty(temp))
               UrsprungProp = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ZusatzProperty");
            //if (temp != null)
            //   ZusatzProp = temp;
            //temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ZeichnungenSuchen");
            if (!string.IsNullOrEmpty(temp))
            {
               if (temp == "1")
                  ZeichnungsSuche = true;
               else
                  ZeichnungsSuche = false;
            }
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "Separieren"); // wird ab v1.2 standardmäßig auf true gesetzt
            if (!string.IsNullOrEmpty(temp))
            {
               if (temp == "1")
                  Trennen = true;
               else if (temp == "0")
                  Trennen = false;
            }
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "PfadBaugruppe");
            if (!string.IsNullOrEmpty(temp))
               PfadBaugruppe = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "PfadBauteil");
            if (!string.IsNullOrEmpty(temp))
               PfadBauTeil = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "PfadCC");
            if (!string.IsNullOrEmpty(temp))
               PfadCC = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "PfadBibliothek");
            if (!string.IsNullOrEmpty(temp))
               PfadBibliothek = temp;
            temp = null;

            SubPfade.Clear();
            SubPfade.Add("");
            temp = Globals.iniMgr.GetValue("KOPIEREN", "SubPfade");
            if (!string.IsNullOrEmpty(temp))
            {
               string[] arr = temp.Split('|');
               if (arr.Length > 0)
                  foreach (string s in arr) SubPfade.Add(s.Trim());
            }
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "MusterBaugruppe");
            if (!string.IsNullOrEmpty(temp))
               FixPatternAsm = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "MusterBauteil");
            if (!string.IsNullOrEmpty(temp))
               FixPatternPart = temp;
            temp = null;

            MusterDefs.Clear();
            int i = 1;
            do
            {
               temp = Globals.iniMgr.GetValue("KOPIEREN", $"{i}_MusterName");
               if (string.IsNullOrEmpty(temp)) break;
               string temp1 = Globals.iniMgr.GetValue("KOPIEREN", $"{i}_MusterIAM");
               string temp2 = Globals.iniMgr.GetValue("KOPIEREN", $"{i}_MusterIPT");

               MusterDefinition mDef = new MusterDefinition(temp, temp1 ?? "", temp2 ?? "");
               MusterDefs.Add(mDef);
               i += 1;
            } while (true);
            temp = null;

            ZusatzProps.Clear();
            temp = Globals.iniMgr.GetValue("KOPIEREN", "ZusatzProps");
            if (!string.IsNullOrEmpty(temp))
            {
               string[] arr = temp.Split('|');
               if (arr.Length > 0)
                  foreach (string s in arr)
                  {
                     string n = s.Trim();
                     if (!string.IsNullOrEmpty(n))
                        ZusatzProps.Add(n);
                  }
            }
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "CleanUp");
            if (!string.IsNullOrEmpty(temp))
               CleanUp = Convert.ToInt32(temp);
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ExplorerPfadBaugruppe");
            if (!string.IsNullOrEmpty(temp))
               ExplorerPfadBauGruppe = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ExplorerPfadBauteil");
            if (!string.IsNullOrEmpty(temp))
               ExplorerPfadBauTeil = temp;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ExplorerSchliessen");
            if (!string.IsNullOrEmpty(temp))
               if (temp == "1")
                  ExplorerAutoClose = true;
               else
                  ExplorerAutoClose = false;
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "ExplorerWarteZeit");
            if (!string.IsNullOrEmpty(temp))
               ExplorerWarteZeit = Convert.ToInt32(temp);
            temp = null;

            temp = Globals.iniMgr.GetValue("KOPIEREN", "NichtAufgelösteIgnorieren");
            if (!string.IsNullOrEmpty(temp))
               if (temp == "1")
                  SkipUnresolvedMessage = true;
               else
                  SkipUnresolvedMessage = false;
            temp = null;

         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler BGkopieren.Settings.Initialisieren: " + ex.Message);
         }
      }
   }
}
