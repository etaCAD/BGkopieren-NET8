/* Ich habe das ganze Formular in C# schreiben müssen, weil es in VB recht geflackert hat
 * und die ToolTips für TreeListview nicht funktioniert haben
 * 
 * v1.3 09.02.2022
 * o Bugfix
 * o Umbenennen StrukturChild -> StrukturProxy
 * o StrukturProxy setzt StatusSymbol für BasisStruktur
 * o ObersteBG bekommt ErfolgreichMeldung wenn keine Zeichnung vorhanden und Remap3D beendet
 * o Kopieren und remapping außerhalb Projekt scheint zu funktionieren in Inventor 2022
 * 
 * v1.4 08.04.2022
 * o ErfolgreichMeldung wenn Zeichnungen überspringen
 * o Zusatz- und UrsprungProp haben nicht funktioniert
 * o immer SiletOperation
 * o Statusmeldungen verfeinert und korrigiert
 * o Auswahl bei ComboBoxen bei NeuerName unterdrückt wenn Formulargröße geändert wird
 * 
 * v1.5 14.04.2022
 * o mNewParents im Proxy setzen damit die Kopieen alle richtig Ihren Eltern zugewiesen werden
 * o Option 'nur wegkopieren' damit Verknüpfen in bestehende Baugruppe verhindert wird
 * o iParts werden separat behandelt
 * 
 * v1.6 20.04.2022
 * o Option 'OrdnerStruktur beibehalten' aktiviert
 * o bei langen Listen immer zum aktuellen Element springen und anzeigen -> mit EnsureModelVisible(ModelObject)
 * + CleariProps zum Löschen von iProperties bei den kopierten Dateien
 * 
 * v1.7 31.05.2022
 * o Fehler mit 'Anmerkungen' in Struktur.AlignChildrenWithBrowserOrder behoben
 * 
 * v1.8 03.06.2022
 * + Kopierte Datei wiederverwenden
 * + iParts
 * 
 * v1.9 15.10.2022
 * Wenn eine Zeichnung mehrere Referenzen hat werden alle Referenzen ersetzt und nicht nur die erste
 * 
 * v2.0 29.10.2022
 * Anpassungen für Allemann: ExplorerFenster, Startwert in separatem Feld, Zusatzspalten
 * ZusatzProp ist jetzt durch ZusatzProps ersetzt; zusatzProp wird nicht mehr angezeigt
 * Leichen entsorgen mit InventoApplication.Documents.CloseAll(True) -> funktioniert aber nicht so richtig
 * 
 * v2.1 14.01.2023, 14.02.2023, 20.02.2023
 * Leichen entsorgen mit CleanUpFiles
 * InventorProps und BenutzerProps bereinigen
 * Kaufteil-Filter
 * ExplorerFenster automatisch schließen (Optional)
 * 
 * v2.2 04.04.2023
 * KaufteilFilter iPartMutter ausschließen -> Mutter auch als Kaufteil deklarieren, dann funktioniert es
 * PhantomFilter
 * Explorer schließt bei Allemann noch nicht -> sollte aber gehen weil jetzt die Standardeinstellung immer true ist und man es separat abschalten muss wenn der Explorer nicht geschlossen werden soll
 * Schreibschutz bei kopierten Dateien entfernen
 * 
 * v2.3 04.11.2023
 * Suche nach fehlenden Referenzen über ini unterdrücken
 * 
 * BibTeile zwicken noch -> Schröther fragen
 * 
 * vorher schauen, ob alle Dateien einen DateiNamen haben, dann sind sie auch gespeichert, falls nicht Fehler ausgeben
 * 
 * Solange ausgewählt wird evt. die Anzahl der Konflikte in der Statuszeile anzeigen
 * evt Überprüfung ob Separieren Unfug ergibt -> ich bekomme es nicht richtig hin das zu überprüfen
 * 
 * Die ganzen Dateien bleiben noch unsichtbar geöffnet. Keine Ahnung wie man die wieder sinnvoll schließen kann -> evt alle Docs durchlaufen und mit .FindWhereUsed schauen wo's verbaut ist. Is glaug is a Schmarrn
 *    Evt kann man von allen sichtbar geöffneten Dateien die Referenzen sammeln. Alle anderen, die dann noch auf sind könnte man schließen -> aber schauen wie man das am Besten machen kann
 *    -> vermutlich erledigt mit v2.1 in CleanUpFiles
 *    -> oder mal hier genauer lesen 2025-02-06: https://forums.autodesk.com/t5/inventor-programming-ilogic/documents-close-all-function-not-working-in-invento-2024/td-p/13297072
 * 
 * 
 * wenn Ordnerstruktur behalten aber irgendwas noch nicht richtig ausgewählt wird gibt es einen unbehandelten Fehler (ich glaub FromPath ist null oder so ähnlich)
 * 
 * Problem bei Allemann: Fehlermeldung bei nicht aufglösten Referenzen verbessern
 * 
 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using Inventor;
using System.Diagnostics;
using Utilities;
using BrightIdeasSoftware;
using Microsoft.VisualBasic;
using System.Drawing.Configuration;
using System.Net.Mime;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleToAttribute("wekoplan")]
[assembly: InternalsVisibleToAttribute("plusplanung")]
[assembly: InternalsVisibleToAttribute("SteinhardtTools")]
//[assembly: InternalsVisibleToAttribute("Charlies3DT")]
[assembly: InternalsVisibleToAttribute("Kopieren")]
[assembly: InternalsVisibleToAttribute("BGkopierenTest")]
namespace BGkopierenC
{

   internal partial class frmBGKopierenC : Form
   {
      //private const bool ShowDebugColumns = true;
      private static string Producer = Globals.PRODUCER;
      private const string RegSection = "BGcopy";
      private const string WindowXPos = "WindowXPos";
      private const string WindowYPos = "WindowYPos";

      private const int MaxCombo = 9; // 0...9 = 10 Einträge
      private const string NewPath = "NewPath";
      private const string NewNameAsm = "NewNameAsm";
      private const string NewNamePart = "NewNamePart";
      private const string NewNameSearch = "NewNameSearch";
      private const string NewNameReplace = "NewNameReplace";
      private const string NewNameTemplate = "NewNameTemplate";
      private const string StartCounterAsm = "StartCounterAsm";
      private const string StartCounterPart = "StartCounterPart";

      private const string OptionTopFolder = "OptionTopFolder";
      private const string OptionSubfolders = "OptionSubfolders";
      private const string OptionHervorheben = "OptionHervorheben";

      private const string OptionSkipDrawing = "OptionSkipDrawing";
      private const string OptionRelativDrawing = "OptionRelativDrawing";
      private const string OptionUrsprung = "OptionUrsprung";
      private const string OptionOnlyCopy = "OptionOnlyCopy";
      private const string OptionSelAsm = "OptionSelAsm";
      private const string OptionSelWAsm = "OptionSelWAsm";
      private const string OptionSelCC = "OptionSelCC";
      private const string OptionSelPart = "OptionSelPart";
      private const string OptionSelSM = "OptionSelSM";
      private const string OptionSelLib = "OptionSelLib";
      private const string OptionSelKaufteil = "OptionSelKaufteil";
      private const string OptionSelPhantom = "OptionSelPhantom";

      private const string KopierenAktiv = "KopierenAktiv";

      private const string TLVColCopy = "colCopy";
      private const string TLVColAnzahl = "colAnzahl";
      private const string TLVColOldName = "colOldName";
      private const string TLVColSeparieren = "colSeparieren";
      private const string TLVColNewName = "colNewName";
      private const string TLVColTrennen = "colTrennen";
      private const string TLVColSubPfad = "colSubPfad";
      private const string TLVColIProp = "colIProp";
      private const string TLVColDwg = "colDwg";
      private const string TLVColStatusImage = "colStatusImage";
      private const string TLVColStatus = "colStatus";
      private const string TLVColStrukturChildID = "colStrukturChildID";  // für Debug
      private const string TLVColBaseID = "colBaseID";  // für Debug
      private const string TLVColParentID = "colParentID";  // für Debug
      private const string TLVColBaseParentID = "colBaseParentID";  // für Debug

      private AssemblyDocument mActiveAsm;
      private List<string> mSelection;
      private ToolTip mToolTip;
      private TopFolderOptionEnum mTopFolderOption = TopFolderOptionEnum.kArbeitsbereich;

      private HighlightSet mHLSgrün, mHLSrot;
      private InteractionEvents interaction = null;

      //private Process mProcessExplAsm, mProcessExplPart;
      //private Process[] mExplorerProcs = { };
      private List<ProcessListDemo.Window> mExplorerWindows = new List<ProcessListDemo.Window>();

      private ImageList ImageList1;
      private ImageList ImageListState;

      public delegate void BGkopierenFormClosedEventHandler(frmBGKopierenC sender);
      public event BGkopierenFormClosedEventHandler BGkopierenFormClosed;

      internal enum TopFolderOptionEnum : int
      {
         kHauptpfad = 0,
         kArbeitsbereich = 1,
         kObersteBaugruppe = 2,
         kOrdnerstrukturBehalten = 3
      }

      public frmBGKopierenC(AssemblyDocument AssemblyDoc, List<string> Selection)
      {
         InitializeComponent();

         mActiveAsm = AssemblyDoc;
         mSelection = Selection;

         // Einstellungen aus ini laden
         Settings.Initialisieren();
         InitializeImageLists();
      }

      private void frmBGKopierenC_Load(object sender, EventArgs e)
      {
         LoadForm();
      }

      private void InitializeImageLists()
      {
         ImageList1 = new ImageList() { ColorDepth = ColorDepth.Depth32Bit, TransparentColor = System.Drawing.Color.Transparent };
         ImageListState = new ImageList() { ColorDepth = ColorDepth.Depth32Bit, TransparentColor = System.Drawing.Color.Transparent };

         ImageList1.Images.Add("Dummy", Properties.Resources.Dummy);
         ImageList1.Images.Add("Bauteil", Properties.Resources.Bauteil);
         ImageList1.Images.Add("Blech", Properties.Resources.Blech);
         ImageList1.Images.Add("CCTeil", Properties.Resources.CCTeil);
         ImageList1.Images.Add("Baugruppe", Properties.Resources.Baugruppe);
         ImageList1.Images.Add("SchweissBaugruppe", Properties.Resources.SchweissBaugruppe);
         ImageList1.Images.Add("Bibliothek", Properties.Resources.Bibliothek);
         ImageList1.Images.Add("dwg", Properties.Resources.dwg);
         ImageList1.Images.Add("idw", Properties.Resources.idw);
         ImageList1.Images.Add("dwgGrau", Properties.Resources.dwgGrau);
         ImageList1.Images.Add("idwGrau", Properties.Resources.idwGrau);
         ImageList1.Images.Add("DWGmulti", Properties.Resources.DWGmulti);
         ImageList1.Images.Add("IDWmulti", Properties.Resources.IDWmulti);
         ImageList1.Images.Add("Separieren", Properties.Resources.Separieren);
         ImageList1.Images.Add("Recycle", Properties.Resources.Recycle);
         ImageList1.Images.Add("Kopieren", Properties.Resources.Kopieren);
         ImageList1.Images.Add("KopieWiederverwenden", Properties.Resources.KopieWiederverwenden);
         ImageList1.Images.Add("SeparierenKonflikt", Properties.Resources.SeparierenKonflikt);
         ImageList1.Images.Add("iPart", Properties.Resources.iPart);
         ImageList1.Images.Add("iPartFactory", Properties.Resources.iPartFactory);
         ImageList1.Images.Add("Kaufteil", Properties.Resources.Kaufteil);
         ImageList1.Images.Add("BautPhantomeil", Properties.Resources.Phantom);


         ImageListState.Images.Add("DummyLeer", Properties.Resources.DummyLeer);
         ImageList1.Images.Add("OK", Properties.Resources.OK);
         ImageList1.Images.Add("Error", Properties.Resources.Error);
         ImageList1.Images.Add("Wait", Properties.Resources.Wait);
         ImageList1.Images.Add("Checked", Properties.Resources.Checked);
         ImageList1.Images.Add("Unchecked", Properties.Resources.Unchecked);
         ImageList1.Images.Add("Fragezeichen", Properties.Resources.Fragezeichen);
         ImageList1.Images.Add("Achtung", Properties.Resources.Achtung);
      }

      private void LoadForm()
      {
         try
         {
            // Health status prüfen
            // geht mit FileDescriptor/DocumentDescriptor (in Hilfe nachschauen) passt noch nicht weil das rekursiv sein muss wie in der Hilfe
            // For Each refFD As FileDescriptor In mActiveAsm.File.ReferencedFileDescriptors
            // If refFD.ReferencedFileType = FileTypeEnum.kAssemblyFileType OrElse
            // refFD.ReferencedFileType = FileTypeEnum.kPartFileType Then
            // If refFD.ReferenceMissing Then
            // MessageBox.Show("Die Baugruppe enthält nicht aufgelöste Referenzen." & vbCrLf & "Der Vorgang kann nicht fortgesetzt werden.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information)
            // Exit Sub
            // End If
            // End If
            // Next

            interaction = Globals.InventorApplication.CommandManager.CreateInteractionEvents();
            interaction.Start();
            interaction.StatusBarText = "Kopieren - sammeln von Informationen";
            interaction.SetCursor(CursorTypeEnum.kCursorTypeWindows, 32514); // Wait Cursor

            if (!Settings.SkipUnresolvedMessage)
            {
               foreach (Document refD in mActiveAsm.AllReferencedDocuments)
               {
                  foreach (DocumentDescriptor refDD in refD.ReferencedDocumentDescriptors)
                  {
                     if (refDD.ReferenceMissing)
                     {
                        MessageBox.Show($"Die Baugruppe enthält nicht aufgelöste Referenzen:\n {refDD.FullDocumentName} \n\nDer Vorgang kann nicht fortgesetzt werden.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        BGkopierenFormClosed?.Invoke(this);
                        this.Close();
                        return;
                     }
                  }
               }
            }

            ssLbl.Text = "";

            cbPfadOption.Items.AddRange(new string[] { "Hauptpfad", "Arbeitsbereich", "oberste Baugruppe", "Ordnerstruktur beibehalten" });

            // Form Events
            SetFormEvents();

            // relativer ZeichnungsPfad nur möglich bei ZeichnungsSuche
            if (Settings.ZeichnungsSuche)
               chkRelativDrawing.Enabled = true;
            else
               chkRelativDrawing.Enabled = false;

            // Einstellungen für TreeListView setzten
            SetTreeListview();

            // Einstellungen aus Reg laden
            LoadSettingsFromReg();

            // Delegaten von TreeListView erstellen
            CreateDelegates();

            // Tooltip 
            InitializeToolTip();

            // HighLightSet
            CreateHighlightSet();

            // Tag in select Button setzten damit Checked/Unchecked dann entsprechend gesetzt wird
            btnSelCheck.Tag = CheckState.Checked;
            btnSelUncheck.Tag = CheckState.Unchecked;
            tsmMarkieren.Tag = CheckState.Checked;
            tsmUnmarkieren.Tag = CheckState.Unchecked;
            tbStartCounterPart.Tag = "Part";
            tbStartCounterAsm.Tag = "Asm";

            // ContextMenu StartCounter -> Explorer öffnen
            // ContextMenü einer TextBox umgehen: https://entwickler-ecke.de/topic_Kontextmenue+einer+TextBox+ersetzen_117255.html&sid=9e74c7d9efe612dafa2500c664f24b18
            //ContextMenu cm = new ContextMenu();
            //MenuItem mi = new MenuItem("Explorer öffnen");
            //mi.Click += delegate (object sender, EventArgs e)
            //{
            //   //Debug.WriteLine(Information.TypeName(sender));
            //   //Debug.WriteLine(Information.TypeName(e));
            //   MenuItem miSender = (MenuItem)sender;
            //   ContextMenu cmSender = (ContextMenu)miSender.Parent;
            //   OpenExplorer(cmSender.SourceControl.Tag);
            //};
            //cm.MenuItems.Add(mi);
            //tbStartCounterAsm.ContextMenu = cm;
            tbStartCounterAsm.ContextMenuStrip = new ContextMenuStrip(); // leeres ContextMenü erstellen damit StandardMenü der Textbox nicht angezeigt wird
            tbStartCounterPart.ContextMenuStrip = new ContextMenuStrip();

            // Fixe Muster setzen wenn in ini vorhanden
            if (!string.IsNullOrEmpty(Settings.FixPatternAsm))
            {
               cbNewNameAsm.Text = Settings.FixPatternAsm;
               cbNewNameAsm.Enabled = false;
               //cbMuster.Enabled = false;
            }

            if (!string.IsNullOrEmpty(Settings.FixPatternPart))
            {
               cbNewNamePart.Text = Settings.FixPatternPart;
               cbNewNamePart.Enabled = false;
               //cbMuster.Enabled = false;
            }

            // Baugruppenstruktr auslesen
            Struktur newStruct;
            if (mSelection.Count > 0)
               newStruct = new Struktur((Document)mActiveAsm, Settings.ZeichnungsSuche, true, mSelection);
            else // nix ausgewählt
               newStruct = new Struktur((Document)mActiveAsm, Settings.ZeichnungsSuche, true);

            StrukturProxy topSC = new StrukturProxy(null, newStruct);
            // StrukturChildren erstellen
            topSC.CreateStrukturChildren(topSC);

            if (!string.IsNullOrEmpty(Settings.UrsprungProp)) topSC.AllStruktsFromTopLevel.ForEach(s => s.SetUrsprungPropName(Settings.UrsprungProp));
            if (!string.IsNullOrEmpty(Settings.ZusatzProp)) topSC.AllStruktsFromTopLevel.ForEach(s => s.ZusatzPropName = Settings.ZusatzProp);

            List<StrukturProxy> strukturChildren = new List<StrukturProxy> { topSC };

            // auf StatusEvents reagieren
            newStruct.StatusChanged += delegate (object sender, StrukturEventArgs _)
            {
               TreeLV.RefreshObject(sender);
               if (sender is Struktur s1)
               {
                  ssLbl.Text = $"[{s1.SourceFileName}]  {s1.StatusText}";
                  ssLbl.Invalidate();
               }
            };

            foreach (StrukturProxy sc in newStruct.StrukturChildren)
            {
               sc.StatusChanged += delegate (object sender, StrukturEventArgs _)
               {
                  TreeLV.RefreshObject(sc);
                  ssLbl.Text = $"[{sc.SourceFileName}]  {sc.StatusText}"; ;
                  ssLbl.Invalidate();
               };

               foreach (StrukturProxy sc2 in sc.StrukturChildren)
               {
                  sc2.StatusChanged += delegate (object sender, StrukturEventArgs _)
                  {
                     TreeLV.RefreshObject(sc2);
                     ssLbl.Text = $"[{sc2.SourceFileName}]  {sc2.StatusText}"; ;
                     ssLbl.Invalidate();
                  };
               }
            }

            // auf Events reagieren wenn Struktur geklont wird
            foreach (StrukturProxy sc in topSC.AllStrukturProxies)
            {
               sc.ReplacedByClone += delegate (object sender, StrukturProxyEventArgs _)
                  {
                     TreeLV.BuildList(); // Tree aktualisieren
                     StrukturProxy child = (StrukturProxy)sender;
                     Debug.WriteLine($"Struktur Replaced Event empfangen: {child.DisplayName}");
                     child.StatusChanged += delegate (object sender1, StrukturEventArgs __)
                     {
                        TreeLV.RefreshObject(child);
                        ssLbl.Text = $"[{child.SourceFileName}]  {child.StatusText}"; ;
                        ssLbl.Invalidate();
                     };
                  };
            }

            TreeLV.SetObjects(strukturChildren);

            // neuen Pfad schon mal setzen; wird dann später immer dynamisch an Struktur übertragen
            foreach (Struktur str in GetAllStrukturen())
               PutNewPath(str);

            TreeLV.ExpandAll();

            // nach Duplikaten suchen
            CheckTreeForDuplicates();

            interaction.SetCursor(CursorTypeEnum.kCursorTypeDefault);
            interaction.StatusBarText = "";

            // Debug-Buttons einschalten
            if (Globals.ADDINMODE)
            {
               btnCheckDuplicates.Visible = false;
               btnTopLevel.Visible = false;
               btnDbgSeparieren.Visible = false;
               chkOpenVisible.Enabled = false;
               btnDbgSelected.Visible = false;
               btnDbgSeparieren.Visible = false;
               btnDbgStop.Visible = false;
               btnDbgAllTree.Visible = false;
               btnDbgCntAsm.Visible = false;
               btnDbgCleanup.Visible = false;
               btnDbgExplorerKill.Visible = false;
            }
            else
               chkOpenVisible.Checked = true; // für DEBUG sichtbar öffnen

         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler frmBGKopieren_Load: " + ex.Message);
         }
         finally
         {
            interaction?.SetCursor(CursorTypeEnum.kCursorTypeDefault);
            interaction.StatusBarText = "";
         }
      }

      #region TreeListView

      private void SetTreeListview()
      {
         TreeLV.OwnerDraw = true;
         TreeLV.SmallImageList = ImageList1;

         // TreeLV.UseHotControls = true;
         TreeLV.UseHotItem = true;
         TreeLV.FullRowSelect = true;

         // CellEdit
         TreeLV.CellEditActivation = ObjectListView.CellEditActivateMode.DoubleClick;
         // TreeLV.AddDecoration(New EditingCellBorderDecoration(True)) ' setzt einen Rahmen um die Zelle, brauchts aber eher net

         TreeLV.UseSubItemCheckBoxes = true;

         TreeLV.UseCellFormatEvents = true;

         colCopy.Name = TLVColCopy;
         colAnzahl.Name = TLVColAnzahl;
         colOldName.Name = TLVColOldName;
         colSeparieren.Name = TLVColSeparieren;
         colNewName.Name = TLVColNewName;
         colSubPfad.Name = TLVColSubPfad;
         colIProp.Name = TLVColIProp;
         colDwg.Name = TLVColDwg;
         colStatusImage.Name = TLVColStatusImage;
         colStatus.Name = TLVColStatus;
         colStrukturChildID.Name = TLVColStrukturChildID;
         colBaseID.Name = TLVColBaseID;
         colParentID.Name = TLVColParentID;
         colBaseParentID.Name = TLVColBaseParentID;

         // ID-Spalten für Debug
         if (Globals.ADDINMODE)
         {
            colStrukturChildID.IsVisible = false;
            colBaseID.IsVisible = false;
            colParentID.IsVisible = false;
            colBaseParentID.IsVisible = false;
         }

         // Spalte Separieren
         if (Settings.Trennen)
            colSeparieren.IsVisible = true;
         else
            colSeparieren.IsVisible = false;

         // Spalte ZusatzProp
         if (Settings.ZusatzProp == "")
            colIProp.IsVisible = false;
         else
         {
            colIProp.IsVisible = true;
            colIProp.Text = Settings.ZusatzProp;
            colIProp.IsEditable = true;
         }

         // Spalten ZusatzProps dynamisch anlegen
         if (Settings.ZusatzProps.Count > 0)
         {
            List<OLVColumn> zusatzColumns = new List<OLVColumn>();
            int i = 0;
            foreach (string zusatzProp in Settings.ZusatzProps)
            {
               OLVColumn zusatzColumn = new OLVColumn();
               zusatzColumns.Add(zusatzColumn);
               zusatzColumn.Name = $"colZusatzProp_{i}";
               zusatzColumn.FillsFreeSpace = true;
               zusatzColumn.MinimumWidth = 50;
               zusatzColumn.Sortable = false;
               zusatzColumn.ToolTipText = $"iProperty: {zusatzProp}";
               zusatzColumn.Text = zusatzProp;
               zusatzColumn.Width = 80;
               zusatzColumn.Tag = zusatzProp;
               zusatzColumn.CellEditUseWholeCell = true;
               i++;

               // ZusatzProperty Lesen
               zusatzColumn.AspectGetter = delegate (object x)
               {
                  if (x is Struktur s)
                  {
                     ZusatzProp zp = s.GetZusatzProp(zusatzProp);
                     if (zp != null)
                        return zp.Wert;
                  }
                  return "";
               };
            }
            TreeLV.AllColumns.InsertRange(5, zusatzColumns);
         }

         // SeparierenButton klappt noch nicht mit Button
         // kommt aus TabDescribedTask
         //colSeparieren.IsButton = true;
         //colSeparieren.ButtonSizing = OLVColumn.ButtonSizingMode.FixedBounds;
         //colSeparieren.ButtonSize = new Size(16, 16);

         //TreeLV.ButtonClick += delegate (object sender, CellClickEventArgs e) {

         //   StrukturChild sc = (StrukturChild)e.Model;

         //   sc.Separieren = !sc.Separieren;

         //   ColumnButtonRenderer rend = new ColumnButtonRenderer();

         //   //Coordinator.ToolStripStatus1 = String.Format("Button clicked: ({0}, {1}, {2})", e.RowIndex, e.SubItem, e.Model);

         //   // We only have one column with a button, but if there was more than one, you would have to check ColumnIndex to see which button was clicked
         //   //ServiceTask task = (ServiceTask)e.Model;
         //   //task.AdvanceToNextState();

         //   //// Just to show off disabled rows, make tasks that are frozen be disabled.
         //   //if (task.Status == ServiceTask.TaskStatus.Frozen)
         //   //   this.olvTasks.DisableObject(e.Model);
         //   //else
         //   //   this.olvTasks.EnableObject(e.Model);

         //   TreeLV.RefreshObject(e.Model);
         //};

         // Separieren  
         // https://stackoverflow.com/questions/12629417/objectlistview-delete-a-row-by-clicking-on-a-designated-column-with-fixed-cont/13191759#13191759
         colSeparieren.IsEditable = true;

         TreeLV.RebuildColumns();

         // jede zweite Zeile anders einfärben
         // TreeLV.UseCellFormatEvents = True
         TreeLV.AlternateRowBackColor = System.Drawing.Color.LightYellow;
         TreeLV.UseAlternatingBackColors = false;// true;

         TreeLV.TriStateCheckBoxes = true;
         // TriStateCheckBox https://stackoverflow.com/questions/14894925/objectlistview-treelistview-auto-tristatechecking

         // Dreiecke für TreeLV zeichnen
         TreeListView.TreeRenderer treeColumnRenderer = TreeLV.TreeColumnRenderer; // vom Demo tabTreeListview geht aber in VB irgendwie nicht
         treeColumnRenderer.IsShowGlyphs = true;
         treeColumnRenderer.UseTriangles = true;
         TreeLV.Refresh();

         // ganze Zelle editieren: https://stackoverflow.com/questions/41363661/c-sharp-objectlistview-undefined-offset-in-cell-editor
         colNewName.CellEditUseWholeCell = true;

         // TreeLV Events
         TreeLV.CellEditFinished += CellEditFinished;
         TreeLV.ItemChecked += TreeLV_ItemChecked;
         TreeLV.FormatCell += TreeLV_FormatCell;
         TreeLV.CellEditStarting += TreeLV_CellEditStarting;
         TreeLV.SelectedIndexChanged += TreeLV_SelectedIndexChanged;
         TreeLV.ItemMouseHover += TreeLV_ItemMouseHover;
         TreeLV.FormatRow += TreeLV_FormatRow;
         TreeLV.CellRightClick += TreeLV_CellRightClick;

         // TreeLV Cell ToolTips
         // http://objectlistview.sourceforge.net/cs/recipes.html#how-can-i-show-more-information-in-the-tooltip-when-the-mouse-hovers-over-a-cell
         // irgendwie klappt das mit der AnzeigeZeit nicht richtig (Probleme nur in VB)
         TreeLV.ShowItemToolTips = false; // muss false sein, sonst kommen die ToolTips vom ListView durch, ich will aber meine eigenen ToolTips anzeigen
         this.TreeLV.CellToolTipShowing += TreeLV_SetToolTip;
      }

      private void CreateDelegates()
      {
         try
         {
            // Can the given object be expanded?
            TreeLV.CanExpandGetter = delegate (object x)
            {
               // passt noch nicht weil jetzt alle bis auf topAsm StrukturChildren sind
               //if (x is StrukturChild)
               //   return false;
               if (x is Struktur s)
                  //// von iParts keine Kinder anzeigen
                  //if (s.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart)
                  //   return false;
                  //else
                  return s.StrukturChildren.Count > 0 ? true : false;
               return false;

               //if (x is Struktur s)
               //   return s.HasChildren;
               //else if (x is TreeChild tc)
               //   return false;
               //else
               //   return false;
            };

            // What objects should belong underneath the given model object?
            TreeLV.ChildrenGetter = delegate (object x)
            {

               if (x is Struktur s)
                  return s.StrukturChildren;
               return null;

               //if (x is Struktur s) return s.TreeChildren;
               //return null;
            };

            // erste Spalte Image
            colCopy.ImageGetter = delegate (object x)
            {

               if (x is Struktur s)
                  if (chkSelKaufTeil.Checked && s.IsKaufTeil)
                     return 20;
                  else if (chkSelPhantom.Checked && s.IsPhantomTeil)
                     return 21;
                  else
                     return (int)s.DocumentTypEnum;

               else
                  return false;
            };

            // erste Spalte DisplayName
            colCopy.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  if (s.IsTopLevelAssembly)
                     return s.DisplayName;
                  else
                     //return $"{s.DisplayName} [{s.Anzahl}]";
                     return s.DisplayName;
               //else if (x is TreeChild tc)
               //   //return $"{tc.ChildStruktur.DisplayName} [{tc.ChildStruktur.Anzahl}]";
               //   return tc.ChildStruktur.DisplayName;
               else
                  return "";
            };

            // Anzahl
            colAnzahl.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.Anzahl;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.Anzahl;
               else
                  return "";
            };

            // alter DateiName
            colOldName.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.SourceFileName;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.SourceFileName;
               else
                  return "";
            };

            //  Kopie DateiName
            colNewName.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.CopyBaseFileName;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.CopyBaseFileName;
               else
                  return "";
            };

            //  SubPfad
            colSubPfad.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.SubPfadVonListe;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.SubPfadVonListe;
               else
                  return "";
            };

            // beide Zeichnungs-Images in Spalte anzeigen
            colDwg.AspectGetter = delegate (object x)
            {
               Struktur str = null;
               if (x is Struktur s)
                  str = s;
               //else if (x is TreeChild tc)
               //   str = tc.ChildStruktur;

               List<int> result = new List<int>();
               if (str != null)
               {
                  if (chkSkipDrawing.Checked || str.KopieWiederverwenden)
                  {
                     if (((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kSingleDwg) == Struktur.DrawingTypeEnum.kSingleDwg) ||
                          (str.DrawingImageEnum & Struktur.DrawingTypeEnum.kMultiDwg) == Struktur.DrawingTypeEnum.kMultiDwg)
                        result.Add(9);
                     if (((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kSingleIdw) == Struktur.DrawingTypeEnum.kSingleIdw) ||
                          (str.DrawingImageEnum & Struktur.DrawingTypeEnum.kMultiIdw) == Struktur.DrawingTypeEnum.kMultiIdw)
                        result.Add(10);
                  }
                  else
                  {
                     if ((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kSingleDwg) == Struktur.DrawingTypeEnum.kSingleDwg)
                        result.Add(7);
                     if ((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kMultiDwg) == Struktur.DrawingTypeEnum.kMultiDwg)
                        result.Add(11);
                     if ((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kSingleIdw) == Struktur.DrawingTypeEnum.kSingleIdw)
                        result.Add(8);
                     if ((str.DrawingImageEnum & Struktur.DrawingTypeEnum.kMultiIdw) == Struktur.DrawingTypeEnum.kMultiIdw)
                        result.Add(12);
                  }
                  //if (chkSkipDrawing.Checked)
                  //{
                  //   if (str.HasDWG) result.Add(9);
                  //   if (str.HasIDW) result.Add(10);
                  //}
                  //else
                  //{
                  //   if (str.HasDWG) result.Add(7);
                  //   if (str.HasIDW) result.Add(8);
                  //}
               }
               return result;
            };
            // ImageRenderer für Zeichnung
            // http://objectlistview.sourceforge.net/cs/ownerDraw.html#owner-draw-label
            ImageRenderer dwgRenderer = new ImageRenderer();
            dwgRenderer.ImageList = ImageList1;
            colDwg.Renderer = dwgRenderer;

            //   StatusText
            colStatus.AspectGetter = delegate (object x)
            {
               if (x is StrukturProxy sc)
                  return sc.StatusText;
               //else if (x is Struktur s)
               //   return s.StatusText;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.StatusText;
               else
                  return "???";
            };

            // StatusImage
            colStatusImage.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return (int)s.Status;
               //else if (x is TreeChild tc)
               //   return (int)tc.ChildStruktur.Status;
               else
                  return null;
            };

            // ImageRenderer für Status
            ImageRenderer statusRenderer = new ImageRenderer();
            statusRenderer.ImageList = ImageListState;
            colStatusImage.Renderer = statusRenderer;

            // CheckStateGetter
            TreeLV.CheckStateGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.CheckState;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.CheckState;
               else
                  return CheckState.Unchecked;
            };

            //  CheckStatePutter
            TreeLV.CheckStatePutter = delegate (object x, CheckState newValue)
            {
               if (x is Struktur s)
                  s.CheckState = newValue;
               //else if (x is TreeChild tc)
               //   tc.ChildStruktur.CheckState = newValue;
               return newValue;
            };

            // ZusatzProperty
            colIProp.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
                  return s.ZusatzPropValue;
               //else if (x is TreeChild tc)
               //   return tc.ChildStruktur.ZusatzPropValue;
               else
                  return "";
            };

            // Separieren-Wiederverwenden
            colSeparieren.ImageGetter = delegate (object x)
               {
                  if (x is Struktur s)
                     if (s.Separieren)
                        if (s.SeparierenKonflikt)
                           return 17;
                        else
                           return 13;
                     else if (s.KopieWiederverwenden)
                        return 16;
                     else
                     {
                        if (s.CheckState == CheckState.Checked)
                           return 15;
                        else
                           return 14;
                     }
                  else
                     return null;
               };

            // StrukturChildID für Debug
            colStrukturChildID.AspectGetter = delegate (object x)
            {
               if (x is StrukturProxy s)
               {
                  return s.StrukturChildID;
               }
               else return null;
            };

            // BaseID für Debug
            colBaseID.AspectGetter = delegate (object x)
            {
               if (x is Struktur s)
               {
                  return s.ID;
               }
               else return null;
            };

            // ParentID für Debug
            colParentID.AspectGetter = delegate (object x)
            {
               if (x is StrukturProxy s)
               {
                  return s.ParentStruktur?.StrukturChildID;
               }
               else return null;
            };

            // BaseParentID für Debug
            colBaseParentID.AspectGetter = delegate (object x)
            {
               if (x is StrukturProxy s)
               {
                  if (s.BasisStruktur.Parents != null)
                  {
                     string txt = "";
                     foreach (Struktur parent in s.BasisStruktur.Parents)
                     {
                        txt += parent.ID + "; ";
                     }

                     if (txt.Length > 0)
                        txt = txt.Remove(txt.LastIndexOf("; "), 2);

                     return txt;
                  }
                  else return s.AllStruktsFromTopLevel.Count;
               }
               else return null;
            };

         }
         catch (Exception ex) //Debug.WriteLine("Fehler frmBGKopieren.CreateDelegates: " + ex.Message);
         {
            Debug.WriteLine("Fehler frmBGKopieren.CreateDelegates: " + ex.Message);
         }
      }

      private void CellEditFinished(object sender, CellEditEventArgs e)
      {
         if (e.Column.Name == TLVColNewName)
         {
            Struktur str = GetStrukturFromObject(e.ListViewItem.RowObject);
            if (str != null)
            {
               str.SetNewFileName(e.NewValue.ToString());
               TreeLV.RefreshObject(str);
            }
         }
         else if (e.Column.Name == "colIProp")
         {
            Struktur str = GetStrukturFromObject(e.ListViewItem.RowObject);
            if (str != null)
            {
               str.ZusatzPropValue = e.NewValue.ToString();
               str.ZusatzPropName = Settings.ZusatzProp;
               TreeLV.RefreshObject(str);
            }
         }
         else if (e.Column.Name.StartsWith("colZusatzProp_"))
         {
            // ZusatzProps Name und Wert merken und erst bein Kopieren schreiben
            Struktur str = GetStrukturFromObject(e.ListViewItem.RowObject);
            if (str != null)
            {
               ZusatzProp zp = str.GetZusatzProp(e.Column.Tag.ToString());
               if (zp != null)
               {
                  zp.Wert = e.NewValue;
                  zp.Modified = true;
               }
               TreeLV.RefreshObject(str);
            }
         }

         CheckTreeForDuplicates();
      }

      private void TreeLV_ItemChecked(object sender, ItemCheckedEventArgs e)
      {
         // Objekte, die dieselbe Struktur haben ebenfalls anhaken und im StrukturElement vermerken
         // Probleme mit CheckState
         // https://sourceforge.net/p/objectlistview/discussion/812923/thread/615a0529/
         // Ergänzung zu TriState https://stackoverflow.com/questions/14894925/objectlistview-treelistview-auto-tristatechecking
         // ganz passt das noch nicht weil man eine einzelne BG nicht separat kopieren kann
         // evt. Strg o.Ä. reinen Haken setzen und Kinder auslassen //   if (Control.ModifierKeys != Keys.Control)
         // bei ALT alle Kinder Haken setzen/entfernen
         OLVListItem sentListItem = (OLVListItem)e.Item;
         Struktur sentStruktur = GetStrukturFromObject(sentListItem.RowObject);
         //return;
         if (sentStruktur != null)
         {
            //if (!sentStruktur.IsTopLevelAssembly) // bei oberster BG nix machen
            //{
            if (sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
                sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech)
            // Teile immer ganz oder gar nicht anhaken
            // Wenn alle Kinder checked dann Eltern auch Checked
            // Wenn alle Kinder unchecked dann Eltern auch Unchecked
            // Wenn Kinder teilweise checked dann Eltern indterminate
            // Das oben stimmt so nicht mehr ganz
            // Indeterminate mache ich jetzt mal nicht mehr, weil das eher verwirrt, also gibts jetzt nur Checked und Unchecked 
            {
               if (sentStruktur.CheckState == CheckState.Checked ||
                   sentStruktur.CheckState == CheckState.Unchecked)
               {
                  //   foreach (Struktur parent in sentStruktur.Parents)
                  //   {
                  //      bool areAllChecked = parent.Children.All(s => s.CheckState == CheckState.Checked); // https://linqsamples.com/linq-to-objects/quantifiers/All-lambda-vb
                  //      bool areAllUnChecked = parent.Children.All(s => s.CheckState == CheckState.Unchecked);
                  //      if (areAllChecked)
                  //         parent.CheckState = CheckState.Indeterminate;
                  //      else if (areAllUnChecked)
                  //         parent.CheckState = CheckState.Indeterminate;
                  //      else
                  //         parent.CheckState = CheckState.Indeterminate;
                  //   }
               }
               else if (sentStruktur.CheckState == CheckState.Indeterminate)
               {
                  sentStruktur.CheckState = CheckState.Unchecked;
                  //foreach (Struktur parent in sentStruktur.Parents)
                  //{
                  //   bool areAllChecked = parent.Children.All(s => s.CheckState == CheckState.Checked); // https://linqsamples.com/linq-to-objects/quantifiers/All-lambda-vb
                  //   bool areAllUnChecked = parent.Children.All(s => s.CheckState == CheckState.Unchecked);
                  //   if (areAllChecked)
                  //      parent.CheckState = CheckState.Checked;
                  //   else if (areAllUnChecked)
                  //      parent.CheckState = CheckState.Indeterminate;
                  //   else
                  //      parent.CheckState = CheckState.Indeterminate;
                  //}
               }
            }

            // bei iPartMember iPartFactory immer mitnehmen
            if (sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart)
            {
               if (sentStruktur.CheckState == CheckState.Checked ||
                   sentStruktur.CheckState == CheckState.Unchecked)
               {
                  sentStruktur.Children.ForEach(c => c.CheckState = sentStruktur.CheckState);
               }
               else if (sentStruktur.CheckState == CheckState.Indeterminate)
               {
                  sentStruktur.CheckState = CheckState.Unchecked;
                  sentStruktur.Children.ForEach(c => c.CheckState = sentStruktur.CheckState);
               }
            }

            // bei iPartFactory iPartMember Haken mit entfernen
            if (sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPartFactory)
            {
               if (sentStruktur.CheckState == CheckState.Unchecked ||
                   sentStruktur.CheckState == CheckState.Indeterminate)
               {
                  sentStruktur.CheckState = CheckState.Unchecked;
                  sentStruktur.Parents.ForEach(p => p.CheckState = CheckState.Unchecked);
               }
            }

            else if (sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
                     sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            {

               if ((ModifierKeys & Keys.Alt) == Keys.Alt) // bei ALT alle Kinder Haken setzen/entfernen  // STRG+ALT Kinder rekursiv behandeln
               {
                  if (!sentStruktur.Separieren)  // Bei Separieren Kinder nicht mitnehmen
                  {
                     // Rekursion wenn Shift zusätzlich gedrückt
                     bool rekursion = (ModifierKeys & Keys.Shift) == Keys.Shift ? true : false;

                     if (sentListItem.CheckState == CheckState.Checked)
                        // sentStruktur.Children.ForEach(c => c.CheckState = CheckState.Checked);
                        CheckChildrenWithFilter(sentStruktur.Children, CheckState.Checked, rekursion);
                     else if (sentListItem.CheckState == CheckState.Unchecked)
                        //sentStruktur.Children.ForEach(c => c.CheckState = CheckState.Unchecked);
                        CheckChildrenWithFilter(sentStruktur.Children, CheckState.Unchecked, rekursion);
                     else if (sentListItem.CheckState == CheckState.Indeterminate)
                     {
                        // sentListItem.CheckState = CheckState.Unchecked; // Indeterminate gibt's in dem Fall nicht. Entweder alles oder nichts.
                        sentStruktur.CheckState = CheckState.Unchecked;
                        //sentStruktur.Children.ForEach(c => c.CheckState = CheckState.Unchecked);
                        CheckChildrenWithFilter(sentStruktur.Children, CheckState.Unchecked, rekursion);
                     }
                  }
                  else  // Indeterminate als Unchecked behandeln
                     if (sentListItem.CheckState == CheckState.Indeterminate)
                     sentStruktur.CheckState = CheckState.Unchecked;
               }
               else // ALT nicht gedrückt
               {
                  if (sentListItem.CheckState == CheckState.Indeterminate)
                     sentStruktur.CheckState = CheckState.Unchecked;
               }
            }

            else if (sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek ||
                     sentStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil)
            {
               if (sentStruktur.CheckState == CheckState.Indeterminate)
               {
                  sentStruktur.CheckState = CheckState.Unchecked;
               }
            }
            //}
            //else // TopLevel
            //{
            //   if (sentListItem.CheckState == CheckState.Indeterminate)
            //      sentListItem.CheckState = CheckState.Unchecked;
            //   sentStruktur.CheckState = CheckState.Unchecked;
            //}

            for (int i = 0; i < TreeLV.Items.Count; i++)
            {
               OLVListItem treeItem = (OLVListItem)TreeLV.Items[i];
               Struktur treeStruktur = GetStrukturFromObject(treeItem.RowObject);

               if (treeStruktur != null)
                  if (treeStruktur is StrukturProxy sc)
                  {
                     //if (treeStruktur.SourceFullFileName == sentStruktur.SourceFullFileName)
                     if (sc.BasisStruktur.Equals(sentStruktur))   // das ist glaub ich noch Schutt funktioniert aber irgendwie doch
                        treeStruktur.CheckState = sentListItem.CheckState;
                  }
            }

            if (sentStruktur.CheckState != CheckState.Checked)
            {
               sentStruktur.ClearStatus();
            }

            CheckTreeForDuplicates();  // incl. TreeLV.BuildList();

            // HighLightSet
            mHLSgrün.Clear();
            foreach (Struktur str in GetAllCheckedStrukturen())
            {
               foreach (ComponentOccurrence occ in mActiveAsm.ComponentDefinition.Occurrences.AllReferencedOccurrences[str.SourceDocument])
               {
                  mHLSgrün.AddItem(occ);
               }
            }
         }
      }

      private void CheckChildrenWithFilter(List<Struktur> children, CheckState checkState, bool rekursiv)
      {
         // beachtet die FilterEinstellung für die Kinder wenn ALT gedrückt, Rekursion wenn zusätzlich SHIFT gedrückt
         foreach (Struktur str in children)
         {

            if (chkSelKaufTeil.Checked && str.IsKaufTeil) continue;
            if (chkSelPhantom.Checked && str.IsPhantomTeil) continue;

            if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe)
            {
               if (chkSelBauGruppe.Checked)
                  str.CheckState = checkState;
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
                     str.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart ||
                     str.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPartFactory)
            {
               if (chkSelBauTeil.Checked)
                  str.CheckState = checkState;
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek)
            {
               if (chkSelBibTeil.Checked)
                  str.CheckState = checkState;
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech)
            {
               if (chkSelBlech.Checked)
                  str.CheckState = checkState;
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil)
            {
               if (chkSelCCTeil.Checked)
                  str.CheckState = checkState;
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            {
               if (chkSelSchweissBauGruppe.Checked)
                  str.CheckState = checkState;
            }
            TreeLV.RefreshObject(str);

            // Rekursion
            if (rekursiv && str.HasChildren) CheckChildrenWithFilter(str.Children, checkState, rekursiv);
         }
      }

      private void TreeLV_FormatRow(object sender, FormatRowEventArgs e)
      {
         if (e.RowIndex == 0) return;

         // Kinder von abgel. Komp überspringen
         //if (e.Model is StrukturChild) return; //  ???

         // Baugruppen hellgrau hinterlegen
         Struktur str = GetStrukturFromObject(e.Model);
         if (str != null)
         {
            //if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
            //    str.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            if (str.HasChildren)
               e.Item.BackColor = System.Drawing.Color.FromArgb(240, 240, 240);   //LightGray;

            //if (str.Separieren)
            //   e.Item.BackColor = System.Drawing.Color.YellowGreen;

            //if (str.SeparierenKonflikt)
            //   e.Item.BackColor = System.Drawing.Color.CadetBlue;
         }
      }

      private void TreeLV_FormatCell(object sender, FormatCellEventArgs e)
      {
         Struktur str = GetStrukturFromObject(e.Model);

         // Suche hervorheben
         if (str != null)
         {

            TreeListView tlv = (TreeListView)sender;

            if (chkHervorheben.Checked && cbSuchen.Text != "")
            {
               if (str.SourceFileNameWithoutExt.Contains(cbSuchen.Text))
               {
                  e.Item.ForeColor = System.Drawing.Color.SeaGreen;
                  Font fnt = new Font(e.Item.Font, FontStyle.Bold);
                  e.Item.Font = fnt;
                  // Hervorgehoben in str vermerken für Auswahl in ContextMenü
                  str.IsSearchResult = true;
               }
               else
               {
                  //TreeListView tlv = (TreeListView)sender;
                  e.Item.ForeColor = tlv.ForeColor;
                  e.Item.Font = tlv.Font;
                  // nichtHervorgehoben in str vermerken für Auswahl in ContextMenü
                  str.IsSearchResult = false;
               }
            }
            else
               // nicht Hervorgehoben in str vermerken für Auswahl in ContextMenü
               str.IsSearchResult = false;

            // alle Baugruppen fett
            if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
                str.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            {
               Font fnt = new Font(e.Item.Font, FontStyle.Bold);
               e.Item.Font = fnt;
            }

            // Kaufteile/PhantomTeile bei aktivem Filter grau 
            if (chkSelKaufTeil.Checked && str.IsKaufTeil || chkSelPhantom.Checked && str.IsPhantomTeil)
               e.Item.ForeColor = System.Drawing.Color.Gray;
            else
               e.Item.ForeColor = tlv.ForeColor;
         }

         // erste Zeile fett
         if (e.RowIndex == 0)
         {
            Font fnt = new Font(e.Item.Font, FontStyle.Bold);
            e.Item.Font = fnt;
         }

         // für DEBUG Struktur und TreeChild anders färben
         //if (!Globals.ADDINMODE)
         //{
         //   if (e.Model is StrukturProxy)
         //      e.Item.ForeColor = System.Drawing.Color.Blue;
         //   else if (e.Model is Struktur)
         //      e.Item.ForeColor = System.Drawing.Color.Green;
         //}
      }

      private void TreeLV_CellEditStarting(object sender, CellEditEventArgs e)
      {
         // ganze Zelle editieren: https://stackoverflow.com/questions/41363661/c-sharp-objectlistview-undefined-offset-in-cell-editor
         // ansonsten bleibt vorne der Bereich des Bildchens immer stehen wegen Icon

         // Left align the edit control
         e.Control.Location = e.CellBounds.Location;

         // Readjust the size of the control to fill the whole cell if CellEditUseWholeCellEffective Is enabled
         if (e.Column.CellEditUseWholeCellEffective)
            e.Control.Size = e.CellBounds.Size;

         // ComboBox für SubPfad
         if (e.Column.Name == TLVColSubPfad)
         {
            Struktur str = GetStrukturFromObject(e.RowObject);
            ComboBox cb = new ComboBox();
            cb.Bounds = e.CellBounds;
            cb.Font = ((TreeListView)sender).Font;
            cb.DropDownStyle = ComboBoxStyle.DropDown;
            cb.Items.AddRange(Settings.SubPfade.ToArray());

            if (str.SubPfadVonListe != "")
               cb.Text = str.SubPfadVonListe;

            cb.TextChanged += delegate (object o, EventArgs args)
            {
               e.NewValue = cb.Text;
               str.SubPfadVonListe = cb.Text;
            };
            e.Control = cb;
         }
         else if (e.Column.Name == TLVColSeparieren)
         {
            // Separieren umschalten durch Doppelklick jetzt verhindern weil es auch KopieWiederverwendne gibt
            //if (e.ListViewItem.Index > 0) ; // TopLevelAsm ausschließen
            //{
            //   e.Cancel = true;
            //   Struktur str = GetStrukturFromObject(e.RowObject);
            //   str.Separieren = !str.Separieren;
            //   TreeLV.RefreshObject(e.RowObject);
            //}
         }
      }

      private void TreeLV_SelectedIndexChanged(object sender, EventArgs e)
      {
         object selObj = TreeLV.SelectedObject;
         if (selObj != null)
         {
            Struktur selectedStruktur = GetStrukturFromObject(selObj);
            if (selectedStruktur == null) return;

            // Vorschaubild aus Document laden
            Bitmap docBitmap = null;
            try
            {
               if (Globals.ADDINMODE) docBitmap = new Bitmap(GetThumb(selectedStruktur.SourceDocument));
            }
            catch (Exception ex)
            {
               Debug.WriteLine("Fehler frmBGkopieren Image für Vorschau: " + ex.Message);
            }

            // Vorschaubild anzeigen
            if (docBitmap != null)
            {
               pbVorschau.SizeMode = PictureBoxSizeMode.StretchImage;
               pbVorschau.Image = docBitmap;
            }
            else
            {
               if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe) docBitmap = Properties.Resources.Baugruppe;
               else if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil) docBitmap = Properties.Resources.Bauteil;
               else if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek) docBitmap = Properties.Resources.Bibliothek;
               else if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech) docBitmap = Properties.Resources.Blech;
               else if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil) docBitmap = Properties.Resources.CCTeil;
               else if (selectedStruktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe) docBitmap = Properties.Resources.SchweissBaugruppe;
               pbVorschau.SizeMode = PictureBoxSizeMode.CenterImage;
               pbVorschau.Image = docBitmap;
            }
         }
         else pbVorschau.Image = null; // nix ausgewählt oder viele
      }

      private void TreeLV_ItemMouseHover(object sender, ListViewItemMouseHoverEventArgs e)
      {
         // könnte man auch SelectedIndexChanged machen
         OLVListItem item = (OLVListItem)e.Item;
         Struktur str = GetStrukturFromObject(item.RowObject);

         if (str != null)
            if (str.CheckState != CheckState.Checked)
            {
               try
               {
                  // HighLightSet
                  mHLSrot.Clear();
                  foreach (ComponentOccurrence occ in mActiveAsm.ComponentDefinition.Occurrences.AllReferencedOccurrences[str.SourceDocument])
                  {
                     mHLSrot.AddItem(occ);
                  }
               }
               catch { }
            }
      }

      private void TreeLV_SetToolTip(object sender, ToolTipShowingEventArgs e)
      {
         // bei Icons aussteigen
         if (e.Column.Name == TLVColStatusImage) return;

         OLVColumn col = e.Column;// ?? null;
         if (col == null) return;

         e.ToolTipControl.AutoPopDelay = 500;
         e.AutoPopDelay = 20000;

         // Dateiname
         if (col.Name == TLVColOldName)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            e.Text = str?.SourceFullFileName;
         }
         // Separieren
         else if (col.Name == TLVColSeparieren)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            if (str != null)
            {
               if (str.Separieren)
                  if (str.SeparierenKonflikt)
                     e.Text = "Separieren-Konflikt\nEltern überprüfen";
                  else
                     e.Text = "Separieren";
               else if (str.KopieWiederverwenden)
                  e.Text = "Kopie wiederverwenden";
               else
               {
                  if (str.Checked)
                     e.Text = "Kopieren";
                  else
                     e.Text = "Quelle wiederverwenden";
               }
            }
         }

         // NewName
         else if (col.Name == TLVColNewName)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            e.Text = str?.GetCopyModelFullFileName();
         }
         // Anzahl
         else if (col.Name == TLVColAnzahl)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            string txt = str.Anzahl.ToString();
            if (!str.IsTopLevelAssembly)
            {
               foreach (Struktur p in str.Parents) // ist noch nicht ganz optimal weil zB als Anzahl 3 angezeigt wird, aber das Kind nur in 2 Eltern vorkommt
               {
                  txt += $"\n {p.SourceFileName}";
               }
               e.Text = txt;
            }
         }
         // Zeichnung
         else if (e.Column.Name == TLVColDwg)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            string txt = "";
            foreach (string s in str.DwgPaths)
               txt += s + "\n";
            foreach (string s in str.IdwPaths)
               txt += s + "\n";

            if (txt.Length > 0)
               txt = txt.Remove(txt.LastIndexOf("\n"), 1);

            e.Text = txt;
         }
         // Status
         else if (col.Name == TLVColStatus)
         {
            OLVListItem olvItem = e.Item;
            Struktur str = GetStrukturFromObject(olvItem.RowObject);
            if (!string.IsNullOrEmpty(str.StatusStrings))
               e.Text = str.StatusStrings;
            else
               e.Text = col.GetStringValue(e.Model);
         }
         // StrukturChilID für Debug
         else if (col.Name == TLVColStrukturChildID)
         {
            OLVListItem olvItem = e.Item;
            StrukturProxy sc = (StrukturProxy)olvItem.RowObject;
            string txt = "StrukturChildren: \n";
            foreach (StrukturProxy child in sc.StrukturChildren)
            {
               txt += child.StrukturChildID + "\n";
            }

            if (txt.Length > 0)
               txt = txt.Remove(txt.LastIndexOf("\n"), 1);

            e.Text = txt;
         }
         // BaseID BaseChildren für Debug
         else if (col.Name == TLVColBaseID)
         {
            OLVListItem olvItem = e.Item;
            StrukturProxy sc = (StrukturProxy)olvItem.RowObject;
            Struktur s = sc.BasisStruktur;
            string txt = "BaseChildren: \n";
            foreach (Struktur child in s.Children)
            {
               txt += child.ID + "\n";
            }

            if (s.Parents != null)
            {
               txt += "\nBaseParents: \n";
               foreach (Struktur parent in s.Parents)
               {
                  txt += parent.ID + "\n";
               }
            }

            if (txt.Length > 0)
               txt = txt.Remove(txt.LastIndexOf("\n"), 1);

            e.Text = txt;
         }


         // der Rest
         else
         {
            string stringValue = col.GetStringValue(e.Model);
            e.Text = stringValue;
         }
      }

      private void TreeLV_CellRightClick(object sender, CellRightClickEventArgs cellRightClickEventArgs)
      {
         //Struktur str = GetStrukturFromObject(cellRightClickEventArgs.Item.RowObject);
         ContextMenuStrip mStrip = new ContextMenuStrip();

         if (cellRightClickEventArgs.Column.Name == TLVColOldName)
         {
            Struktur str = GetStrukturFromObject(cellRightClickEventArgs.Item.RowObject);

            ToolStripMenuItem mItem = new ToolStripMenuItem("Name in Suche kopieren");
            mStrip.Items.Add(mItem);

            mStrip.ItemClicked += delegate (object _, ToolStripItemClickedEventArgs e)
            {
               cbSuchen.Text = str.SourceFileNameWithoutExt;
            };
         }
         // Separieren
         if (cellRightClickEventArgs.Column.Name == TLVColSeparieren &&
             cellRightClickEventArgs.RowIndex > 0) // TopLevelAsm ausschließen
         {
            StrukturProxy sc = (StrukturProxy)cellRightClickEventArgs.Item.RowObject; //(StrukturChild)str; // (StrukturChild)cellRightClickEventArgs.Item.RowObject;  // hier brauche ich das StrukturChild
            Debug.WriteLine($"RechtsKlick Type: {Information.TypeName(sc)}");
            ToolStripMenuItem mItemSeparieren = new ToolStripMenuItem("Separieren", ImageList1.Images[13]);
            ToolStripMenuItem mItemWiederverwenden = new ToolStripMenuItem("Kopie wiederverwenden", ImageList1.Images[16]);
            mStrip.Items.Add(mItemSeparieren);
            // KopieWiederverwenden nur anzeigen wenn Kopie existiert
            if (sc.CopyModelFileAlreadyExists || sc.KopieWiederverwenden)
               mStrip.Items.Add(mItemWiederverwenden);

            mItemSeparieren.Checked = sc.Separieren;
            mItemWiederverwenden.Checked = sc.KopieWiederverwenden;

            if (sc.Separieren)
               mItemWiederverwenden.Enabled = false;

            mStrip.ItemClicked += delegate (object _, ToolStripItemClickedEventArgs e)
            {
               if (e.ClickedItem.Text == "Separieren")
                  sc.Separieren = !sc.Separieren;
               else if (e.ClickedItem.Text == "Kopie wiederverwenden")
                  sc.KopieWiederverwenden = !sc.KopieWiederverwenden;
               //TreeListView tlv = (TreeListView)cellRightClickEventArgs.ListView;
               //tlv.RefreshObject(sc); // hat mal Probleme gemacht
            };
         }

         // Set the MenuStrip property to have the TLV show the context menu at the mouse position.
         if (mStrip.Items.Count > 0) cellRightClickEventArgs.MenuStrip = mStrip;
      }

      private bool SomethingChecked(bool ShowMessage)
      {
         bool result = false;

         if (GetAllCheckedStrukturen().Count > 0)
            result = true;
         else if (ShowMessage)
            MessageBox.Show("Es sind keine Elemente gewählt. \nDie Aktion bewirkt kein Ergebnis.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);

         return result;
      }

      private void CheckTreeForDuplicates()
      {
         // auf Duplikate prüfen
         Struktur top = (Struktur)TreeLV.GetModelObject(0);
         top?.CheckForKonflikte();

         TreeLV.BuildList();
      }

      private List<Struktur> GetAllCheckedStrukturen()
      {
         // Sammelt alle angehakten StrukturElemente
         List<Struktur> result = new List<Struktur>();

         foreach (object x in TreeLV.CheckedObjects)
         {
            Struktur s = GetStrukturFromObject(x);
            if (s != null)
               if (!result.Contains(s)) result.Add(s);
         }
         return result;
      }

      private List<Struktur> GetAllStrukturen()
      {
         // Sammelt alle StrukturElemente
         Struktur top = (Struktur)TreeLV.GetModelObject(0);
         if (top != null)
            return top.AllStruktsFromTopLevel;
         else
            return new List<Struktur>();
      }

      #endregion

      #region Methoden
      private void SetFormEvents()
      {
         this.FormClosing += FrmBGKopierenC_FormClosing;
         this.chkSkipDrawing.CheckedChanged += ChkSkipDrawing_CheckedChanged;
         this.chkWriteUrsprung.CheckedChanged += ChkWriteUrsprung_CheckedChanged;
         this.chkSubFoldersFromSettings.CheckedChanged += NeuerPfadHandler;
         this.cbHauptPfad.TextChanged += NeuerPfadHandler;
         this.cbPfadOption.SelectedIndexChanged += CbHauptPfad_SelectedIndexChanged;
         this.cbPfadOption.SelectedIndexChanged += NeuerPfadHandler;
         this.btnStart.Click += BtnStart_Click;
         this.btnPath.Click += BtnPath_Click;
         //this.btnCancel.Click += delegate (object sender, EventArgs e) { this.Close(); };
         this.btnCancel.Click += BtnCancel_Click;
         this.btnSelCheck.Click += BtnSeletionClick;
         this.btnSelUncheck.Click += BtnSeletionClick;
         this.btnRename.Click += BtnRename_Click;
         this.btnReplace.Click += BtnReplace_Click;
         this.chkHervorheben.CheckedChanged += ChkHervorheben_CheckedChanged;
         this.cbSuchen.TextChanged += CbSuchen_TextChanged;
         this.cbMuster.SelectedIndexChanged += CbMuster_SelectedIndexChanged;
         this.chkHervorheben.MouseDown += ChkHervorheben_MouseDown;
         this.tsmMarkieren.Click += ToolStripMenuItem_Click;
         this.tsmUnmarkieren.Click += ToolStripMenuItem_Click;
         this.GroupBoxNewName.Resize += GroupBoxNewName_Resize;
         this.tbStartCounterAsm.MouseDown += TbStartCounter_MouseDown;
         this.tbStartCounterPart.MouseDown += TbStartCounter_MouseDown;
         this.tbStartCounterAsm.Validating += TbStartCounter_Validating;
         this.tbStartCounterPart.Validating += TbStartCounter_Validating;
         this.chkSelKaufTeil.CheckedChanged += delegate (object sender, EventArgs e) { TreeLV.BuildList(); }; // Kaufteile bekommen anderes Symbol, daher neu zeichnen
         this.chkSelPhantom.CheckedChanged += delegate (object sender, EventArgs e) { TreeLV.BuildList(); }; // Phantomteile bekommen anderes Symbol, daher neu zeichnen

         // DebugFunktionen
         this.chkOpenVisible.CheckedChanged += ChkOpenVisible_CheckedChanged;
         this.btnCheckDuplicates.Click += BtnCheckDuplicates_Click;
         this.btnTopLevel.Click += BtnTopLevel_Click;
         this.btnDbgStop.Click += BtnDbgStop_Click;
         this.btnDbgAllTree.Click += BtnDbgAllTree_Click;
         this.btnDbgSelected.Click += BtnDbgSelected_Click;
         this.btnDbgSeparieren.Click += BtnDbgSeparieren_Click;
         this.btnDbgCntAsm.Click += BtnDbgCntAsm_Click;
         this.btnDbgCleanup.Click += BtnDbgCleanup_Click;
         this.btnDbgExplorerKill.Click += BtnDbgExplorerKill_Click;
      }

      private void TbStartCounter_Validating(object sender, CancelEventArgs e)
      {
         System.Windows.Forms.TextBox tb = (System.Windows.Forms.TextBox)sender;

         if (string.IsNullOrWhiteSpace(tb.Text) || string.IsNullOrEmpty(tb.Text))
         {
            e.Cancel = false;
            return;
         }
         else  // es steht was drin im TextFeld
         {
            foreach (char x in tb.Text)
            {
               if (!Char.IsDigit(x))
               {
                  e.Cancel = true;
                  return;
               }
            }
         }
         e.Cancel = false;
      }

      private void TbStartCounter_MouseDown(object sender, MouseEventArgs e)
      {
         if (e.Button == MouseButtons.Right)
         {
            System.Windows.Forms.TextBox tb = (System.Windows.Forms.TextBox)sender;
            CreateExplorerContextMenu(tb);
         }
         void CreateExplorerContextMenu(System.Windows.Forms.TextBox tb)  // interne Funktion
         {
            ContextMenuStrip ms = new ContextMenuStrip();
            string txt = "";
            if (tb.Tag.ToString() == "Asm")
               txt = "Explorer für Baugruppen öffnen";
            else if (tb.Tag.ToString() == "Part")
               txt = "Explorer für Bauteile öffnen";
            ToolStripMenuItem miExplorer = new ToolStripMenuItem(txt, Properties.Resources.Explorer.ToBitmap());
            //ToolStripMenuItem miExpBGAutoClose = new ToolStripMenuItem()
            ms.Items.Add(miExplorer);
            ms.Show(tb, 30, 5);

            ms.ItemClicked += delegate (object _, ToolStripItemClickedEventArgs _e)
            {
               //öffnet den Explorer im Verzeichnis der Baugruppen/Bauteile 
               string hauptPfad = "";

               // neuen HauptPfad anhand der Einstellungen im Fenster bestimmen  
               Struktur topStr = (StrukturProxy)TreeLV.GetModelObject(0);

               if (mTopFolderOption == TopFolderOptionEnum.kHauptpfad) hauptPfad = cbHauptPfad.Text;
               else if (mTopFolderOption == TopFolderOptionEnum.kArbeitsbereich) hauptPfad = topStr.ProjMgr.ActiveDesignProject.WorkspacePath;
               else if (mTopFolderOption == TopFolderOptionEnum.kObersteBaugruppe) hauptPfad = System.IO.Path.GetDirectoryName(topStr.SourceFullFileName);
               else if (mTopFolderOption == TopFolderOptionEnum.kOrdnerstrukturBehalten)
               {
                  if (tb.Tag.ToString() == "Asm")  // ZusatzPfade aus ini verarbeiten
                     hauptPfad = System.IO.Path.Combine(cbHauptPfad.Text, Settings.ExplorerPfadBauGruppe);
                  else if (tb.Tag.ToString() == "Part")
                     hauptPfad = System.IO.Path.Combine(cbHauptPfad.Text, Settings.ExplorerPfadBauTeil);

               }
               // UnterordnerPfad von ini anhängen
               string subFolderPathFromIni = "";
               if (chkSubFoldersFromSettings.Enabled)
                  if (chkSubFoldersFromSettings.Checked)
                  {
                     if (tb.Tag.ToString() == "Asm")
                        subFolderPathFromIni = Settings.PfadBaugruppe;
                     else if (tb.Tag.ToString() == "Part")
                        subFolderPathFromIni = Settings.PfadBauTeil;
                  }

               hauptPfad = System.IO.Path.Combine(hauptPfad, subFolderPathFromIni);

               // Explorer öffnen https://www.vbarchiv.net/tipps/tipp_2290-windows-explorer-ffnen-und-datei-ordner-markieren.html
               if (hauptPfad.Length > 0)  // schauen ob Verzeichnis überhaupt existiert
                  if (System.IO.Directory.Exists(hauptPfad))
                     if (tb.Tag.ToString() == "Asm")
                        OpenExplorer(hauptPfad);
                     else if (tb.Tag.ToString() == "Part")
                        OpenExplorer(hauptPfad);
                     else
                        MessageBox.Show($"Der Pfad '{hauptPfad}' existiert nicht.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);
                  else
                     MessageBox.Show($"Beim Öffnen des Explorers ist ein Fehler passiert.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);

               void OpenExplorer(string pfad)  // lokale Funktion
               {
                  List<ProcessListDemo.Window> vorWindows = new List<ProcessListDemo.Window>();
                  List<ProcessListDemo.Window> nachWindows = new List<ProcessListDemo.Window>();

                  //Alle vorhandenen Fenster bestimmen
                  Windows windows = new Windows();

                  //Alle Fenster durchgehen und ExplorerFenster suchen
                  foreach (ProcessListDemo.Window w in windows.lstWindows)
                     if (w.winVisible && w.winClass.ToLower() == "cabinetwclass")
                        vorWindows.Add(w);

                  int winCountBefore = windows.winCountVisible();

                  Stopwatch stp = new Stopwatch();
                  stp.Start();

                  //// Debugausgabe vor Windows
                  /////Debug.WriteLine("");
                  //foreach (ProcessListDemo.Window p in vorWindows) { Debug.WriteLine($"vor Window Id: {p.winHandle.ToString()}; Title {p.winTitle}"); }
                  Debug.WriteLine($"winCountBefore {winCountBefore}");

                  Process.Start(new ProcessStartInfo("explorer", "/e," + pfad));

                  do  // warten bis ExplorerFenster existiert oder WarteZeit abgelaufen ist
                  {
                     // Liste aktualisieren
                     windows.getWindows();
                     Debug.WriteLine($"stp {stp.ElapsedMilliseconds}  winCountVisible {windows.winCountVisible()}");
                  }
                  while (windows.winCountVisible() <= winCountBefore && stp.ElapsedMilliseconds < Settings.ExplorerWarteZeit);

                  stp.Stop();

                  //Alle Fenster durchgehen und ExplorerFenster suchen
                  foreach (ProcessListDemo.Window w in windows.lstWindows)
                     if (w.winVisible && w.winClass.ToLower() == "cabinetwclass")
                        nachWindows.Add(w);

                  //// Debugausgabe nach Windows
                  //foreach (ProcessListDemo.Window p in nachWindows) { Debug.WriteLine($"nach Window Id: {p.winHandle.ToString()}; Title {p.winTitle}"); }

                  var x = nachWindows.Except(vorWindows, new WindowComparer()).ToList();

                  //// Debugausgabe nach Windows verschneidung
                  //foreach (ProcessListDemo.Window p in x) { Debug.WriteLine($"ExceptResult Id: {p.winHandle.ToString()}; Title {p.winTitle}"); }

                  mExplorerWindows = mExplorerWindows.Union(x).ToList();
               }
            };
         }
      }

      public static void ResetWindowPosition(int newXPos, int newYPos)
      {
         // Fensterposition zurücksetzen
         Interaction.SaveSetting(Producer, RegSection, WindowXPos, newXPos.ToString());
         Interaction.SaveSetting(Producer, RegSection, WindowYPos, newYPos.ToString());
      }

      private void BtnStart_Click(object sender, EventArgs e)
      {
         ProjectPath tempProjectPath = null;
         try
         {
            Debug.WriteLine("\n\rKopieren START");

            if (SomethingChecked(true))
            {

               // in der reg markieren, dass gerade kopiert wird damit die AutomatischeAnzahl bei steinhardt blockiert wird
               SetRegBlocker();

               // Separieren für vorgemerkte Strukturen durchführen
               StrukturProxy topNode = (StrukturProxy)TreeLV.GetModelObject(0);
               foreach (StrukturProxy sc in topNode.AllStrukturProxies)
               {
                  if (sc.Separieren) sc.Separiere();
               }
               TreeLV.BuildList();

               List<Struktur> checkedStructs = GetAllCheckedStrukturen();

               // Fehler bei leerem CopyBaseFileName setzen  -> brauchts nicht mehr da bei leeren CopyBaseFileName der alte Name verwendet wird
               // checkedStructs.ForEach(s => s.CheckForEmptyCopyBaseFileName());

               // Status auf Fehler prüfen
               List<Struktur> fehler = checkedStructs.FindAll(s => (s.CheckState == CheckState.Checked) && (s.Status == Struktur.StatusInfo.AchtungEnum));
               if (fehler.Count > 0)
               {
                  MessageBox.Show($"Es wurden {fehler.Count} Probleme gefunden die vor dieser Aktion behoben werden müssen.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);
                  return;
               }

               // Hauptpfad temporär in Arbeitsgruppen einfügen wegen DateiauflösungProbleme  // prüfen ob das nicht anderweitig Probleme macht
               // vielleicht muss das Projekt gespeichert werden damit die Änderungen funktionieren
               // mit Inv 2022 scheint's zu klappen
               if (mTopFolderOption == TopFolderOptionEnum.kHauptpfad)
               {
                  string tempName = "Kopieren Hauptpfad";
                  System.IO.Directory.CreateDirectory(cbHauptPfad.Text);
                  DesignProject designProj = Globals.InventorApplication.DesignProjectManager.ActiveDesignProject;
                  foreach (ProjectPath p in designProj.WorkgroupPaths)
                     if (p.Name == tempName)
                     {
                        tempProjectPath = p;
                        break;
                     }

                  if (tempProjectPath == null)
                     tempProjectPath = designProj.WorkgroupPaths.Add(tempName, cbHauptPfad.Text);
                  else
                     tempProjectPath.Path = cbHauptPfad.Text;
               }

               interaction?.SetCursor(CursorTypeEnum.kCursorTypeWindows, 32514); // Wait Cursor
               interaction.StatusBarText = "Kopieren...";

               // 3D kopieren
               foreach (Struktur s in checkedStructs)
               {
                  Debug.WriteLine($"Copy3D Type: {Information.TypeName(s)}");
                  Debug.WriteLine(s.DisplayName + " - 3D kopieren");

                  // erst mal den alten Status löschen
                  s.ClearStatus();

                  // 3D-Modell kopieren
                  s.Copy3D(colIProp.IsVisible, chkWriteUrsprung.Checked); // Wenn Spalte Sichtbar, dann ZusatzProp schreiben

                  // neue Eltern setzen
                  s.SetNewParent(chkOnlyCopy.Checked);

                  // TreeLV.RefreshObject(s)
                  TreeLV.RefreshObject(s);
                  TreeLV.Refresh();
                  TreeLV.EnsureModelVisible(s);
               }

               //return;

               // 3D neu verknüpfen
               foreach (Struktur s in checkedStructs)
               {
                  Debug.WriteLine(s.DisplayName + " - 3D verknüpfen");
                  s.Remap3D(chkSkipDrawing.Checked);
                  // TreeLV.RefreshObject(s)
                  TreeLV.RefreshObject(s);
                  TreeLV.Refresh();
                  TreeLV.EnsureModelVisible(s);
               }

               //return;

               // Zeichnungen kopieren
               if (!chkSkipDrawing.Checked)
               {
                  foreach (Struktur s in checkedStructs)
                  {
                     if (s.HasDWG || s.HasIDW) { Debug.WriteLine(s.DisplayName + " - Zeichnung kopieren"); }
                     if (Settings.ZeichnungsSuche)
                        s.CopyDWGs(chkWriteUrsprung.Checked, chkRelativDrawing.Enabled && chkRelativDrawing.Checked);
                     else
                        s.CopyDWG(chkWriteUrsprung.Checked);

                     TreeLV.RefreshObject(s);
                     TreeLV.Refresh();
                     TreeLV.EnsureModelVisible(s);
                  }
               }

               // geöffnete Dateien wieder schließen bringt aber nix sorecht
               //foreach (Struktur s in checkedStructs)
               //{
               //   try
               //   {
               //      Debug.WriteLine("Close CopyModelDocument: " + System.IO.Path.GetFileName(s.CopyModelDocument?.FullFileName));
               //      s.CopyModelDocument?.Close();
               //   }
               //   catch (Exception ex)
               //   {
               //      Debug.WriteLine("Fehler Closing CopyModelDocument: " + ex.Message);
               //   }
               //}

               btnStart.Enabled = false;

               // Leichen entsorgen https://forums.autodesk.com/t5/inventor-ilogic-and-vb-net-forum/force-inventor-to-close-all-files-which-are-not-used-in-any/m-p/10857248#M133117
               // klappt noch nicht richtig
               Globals.InventorApplication.Documents.CloseAll(true);

               // Leichen auf andere Art entsorgen
               CleanUpFiles();
            }
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler frmBGKopieren_Start: " + ex.Message);
         }
         finally
         {
            UnsetRegBlocker();
            tempProjectPath?.Delete();
            interaction.SetCursor(CursorTypeEnum.kCursorTypeDefault);
            interaction.StatusBarText = "";
            interaction.Stop();
         }
      }

      private void BtnPath_Click(object sender, EventArgs e)
      {
         DesignProjectManager projMgr = Globals.InventorApplication.DesignProjectManager;

         FolderBrowserDialog1.ShowNewFolderButton = true;
         // WorkspacePath setzen
         FolderBrowserDialog1.SelectedPath = projMgr.ActiveDesignProject.WorkspacePath;
         DialogResult result = FolderBrowserDialog1.ShowDialog();
         if (result == DialogResult.OK)
            cbHauptPfad.Text = FolderBrowserDialog1.SelectedPath;
      }

      private void BtnSeletionClick(object sender, EventArgs e)
      {
         // setzt die Haken im Baum entsprechend der Checkboxen
         Button btn = (Button)sender;
         CheckState check = (CheckState)btn.Tag;

         for (int i = 0; i < TreeLV.Items.Count; i++)
         {
            OLVListItem treeItem = (OLVListItem)TreeLV.Items[i];
            Struktur str = GetStrukturFromObject(treeItem.RowObject);

            if (str == null) continue;

            if (chkSelKaufTeil.Checked && str.IsKaufTeil) continue;
            if (chkSelPhantom.Checked && str.IsPhantomTeil) continue;

            if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe)
            {
               if (chkSelBauGruppe.Checked)
               {
                  treeItem.CheckState = check; // bewirkt nix??
                  str.CheckState = check;
               }
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
                     str.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart ||
                     str.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPartFactory)
            {
               if (chkSelBauTeil.Checked)
               {
                  treeItem.CheckState = check;
                  str.CheckState = check;
               }
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek)
            {
               if (chkSelBibTeil.Checked)
               {
                  treeItem.CheckState = check;
                  str.CheckState = check;
               }
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech)
            {
               if (chkSelBlech.Checked)
               {
                  treeItem.CheckState = check;
                  str.CheckState = check;
               }
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil)
            {
               if (chkSelCCTeil.Checked)
               {
                  treeItem.CheckState = check;
                  str.CheckState = check;
               }
            }
            else if (str.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            {
               if (chkSelSchweissBauGruppe.Checked)
               {
                  treeItem.CheckState = check;
                  str.CheckState = check;
               }
            }
            TreeLV.RefreshObject(str);
            //TreeLV.BuildList();
         }
      }

      private void BtnRename_Click(object sender, EventArgs e)
      {
         ComboSortierer(cbNewNameAsm);
         ComboSortierer(cbNewNamePart);

         if (SomethingChecked(true))
         {

            // neuen HauptPfad bestimmen  
            string neuerHauptPfad = "";

            if (mTopFolderOption == TopFolderOptionEnum.kHauptpfad) neuerHauptPfad = cbHauptPfad.Text;
            else if (mTopFolderOption == TopFolderOptionEnum.kArbeitsbereich) neuerHauptPfad = Globals.InventorApplication.DesignProjectManager.ActiveDesignProject.WorkspacePath;
            else if (mTopFolderOption == TopFolderOptionEnum.kObersteBaugruppe)
            {
               Struktur top = (Struktur)TreeLV.GetModelObject(0);
               neuerHauptPfad = System.IO.Path.GetDirectoryName(top.SourceFullFileName);
            }
            else if (mTopFolderOption == TopFolderOptionEnum.kOrdnerstrukturBehalten) neuerHauptPfad = cbHauptPfad.Text;

            // If mTopFolderOption = TopFolderOptionEnum.kHauptpfad OrElse mTopFolderOption = TopFolderOptionEnum.kArbeitsbereich Then ' prüfen ob das so passt
            if (!System.IO.Directory.Exists(neuerHauptPfad))
            {
               MessageBox.Show("Der angegebene Hauptpfad Pfad existiert nicht." + Constants.vbCrLf + "Bitte geben sie einen gültigen Pfad an bzw. bestimmen sie einen Arbeitsbereich in den Projekteinstellungen um den Vorgang fortzusetzen.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);
               return;
            }

            // NameManager anlegen
            NewNameManager nameMgr = new NewNameManager(cbNewNameAsm.Text, cbNewNamePart.Text);

            // Startwerte aus TextBox übertragen
            nameMgr.PutCounterStartValueFromExtern("[<C10>]", tbStartCounterAsm.Text);
            nameMgr.PutCounterStartValueFromExtern("[<C20>]", tbStartCounterPart.Text);

            // umbenennen   
            foreach (Struktur str in GetAllCheckedStrukturen())
            {
               // neuen Namen setzen
               nameMgr.PutNewName(str);

               PutNewPath(str);
            }
         }

         // nach Duplikaten suchen
         CheckTreeForDuplicates();
      }

      private void BtnReplace_Click(object sender, EventArgs e)
      {
         ComboSortierer(cbSuchen);
         ComboSortierer(cbErsetzen);

         if (SomethingChecked(true))
         {
            // umbenennen
            foreach (Struktur str in GetAllCheckedStrukturen())
            {
               str.CopyBaseFileName = str.SourceFileNameWithoutExt.Replace(cbSuchen.Text, cbErsetzen.Text);
               TreeLV.RefreshObject(str);
            }
         }

         // nach Duplikaten suchen
         CheckTreeForDuplicates();
      }

      private void PutNewPath(Struktur struktur)
      {
         // neuen HauptPfad anhand der Einstellungen im Fenster bestimmen  
         string neuerHauptPfad = "";

         if (mTopFolderOption == TopFolderOptionEnum.kHauptpfad) neuerHauptPfad = cbHauptPfad.Text;
         else if (mTopFolderOption == TopFolderOptionEnum.kArbeitsbereich) neuerHauptPfad = struktur.ProjMgr.ActiveDesignProject.WorkspacePath;
         else if (mTopFolderOption == TopFolderOptionEnum.kObersteBaugruppe)
         {
            Struktur top = (Struktur)TreeLV.GetModelObject(0);
            neuerHauptPfad = System.IO.Path.GetDirectoryName(top.SourceFullFileName);
         }
         else if (mTopFolderOption == TopFolderOptionEnum.kOrdnerstrukturBehalten) neuerHauptPfad = cbHauptPfad.Text;

         // bei kOrdnerstrukturBehalten HauptPfad hier für jedes Str separat bestimmen
         if (mTopFolderOption == TopFolderOptionEnum.kOrdnerstrukturBehalten)
         {
            // Pfad Arbeitsbereich
            string fromPath = struktur.ProjMgr.ActiveDesignProject.WorkspacePath;

            // Pfad zu SourceDoc
            string toPath = System.IO.Path.GetDirectoryName(struktur.SourceFullFileName);
            // realtiven Pfad holen
            string relPath = GetRelativePath(fromPath, toPath);

            Debug.WriteLine("Neuer Pfad für: " + struktur.DisplayName);
            Debug.WriteLine("     From Pfad: " + fromPath);
            Debug.WriteLine("       To Pfad: " + toPath);
            Debug.WriteLine("Relativer Pfad: " + relPath);

            // hier noch neuen Pfad setzen: neuer HauptPfad & relativerAnteil
            neuerHauptPfad = System.IO.Path.Combine(neuerHauptPfad, relPath);

            struktur.UseiPartSubPfad = false; // iPart SUbPfad abschalten, weil der bei dieser Option ja schon automatisch mitkommt
         }
         else
         {
            struktur.UseiPartSubPfad = true;
         }

         // UnterordnerPfad von ini anhängen
         string subFolderPathFromIni = "";
         if (chkSubFoldersFromSettings.Enabled)
         {
            if (chkSubFoldersFromSettings.Checked)

               if (struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
                   struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe) subFolderPathFromIni = Settings.PfadBaugruppe;

               else if (struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
                       struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech) subFolderPathFromIni = Settings.PfadBauTeil;

               else if (struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil) subFolderPathFromIni = Settings.PfadCC;

               else if (struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek) subFolderPathFromIni = Settings.PfadBibliothek;
         }

         // neuen Pfad setzen
         NewNameManager.PutNewPath(struktur, neuerHauptPfad, subFolderPathFromIni);

         TreeLV.RefreshObject(struktur);
      }

      private void BtnCancel_Click(object sender, EventArgs e)
      {

         if (Settings.ExplorerAutoClose)
            foreach (ProcessListDemo.Window w in mExplorerWindows)
               Declarations.SendMessage(w.winHandle, Declarations.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

         this.Close();
      }

      private void FrmBGKopierenC_FormClosing(object sender, FormClosingEventArgs e)
      {
         // Werte in reg speichern

         double XPos, YPos;
         XPos = this.Location.X;
         YPos = this.Location.Y;

         Interaction.SaveSetting(Producer, RegSection, WindowXPos, XPos.ToString());
         Interaction.SaveSetting(Producer, RegSection, WindowYPos, YPos.ToString());

         // 0 = False / 1 = True
         // SaveSetting(Producer, RegSection, OptionProjectPath, IIf(chkPathFromProject.Checked, "1", "0"))   // https://stackoverflow.com/questions/822810/iif-equivalent-in-c-sharp
         Interaction.SaveSetting(Producer, RegSection, OptionSubfolders, chkSubFoldersFromSettings.Checked ? "1" : "0");//   IIf(chkSubFoldersFromSettings.Checked, "1", "0"));
         Interaction.SaveSetting(Producer, RegSection, OptionSkipDrawing, chkSkipDrawing.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionRelativDrawing, chkRelativDrawing.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionUrsprung, chkWriteUrsprung.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionOnlyCopy, chkOnlyCopy.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelAsm, chkSelBauGruppe.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelWAsm, chkSelSchweissBauGruppe.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelCC, chkSelCCTeil.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelPart, chkSelBauTeil.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelSM, chkSelBlech.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelLib, chkSelBibTeil.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelKaufteil, chkSelKaufTeil.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionSelPhantom, chkSelPhantom.Checked ? "1" : "0");
         Interaction.SaveSetting(Producer, RegSection, OptionHervorheben, chkHervorheben.Checked ? "1" : "0");

         Interaction.SaveSetting(Producer, RegSection, OptionTopFolder, System.Convert.ToInt32(mTopFolderOption).ToString()); // cbTopFolder.SelectedIndex.ToString)

         Interaction.SaveSetting(Producer, RegSection, StartCounterAsm, tbStartCounterAsm.Text);
         Interaction.SaveSetting(Producer, RegSection, StartCounterPart, tbStartCounterPart.Text);

         // Pfad
         ComboSortierer(cbHauptPfad);
         for (int i = 0; i < cbHauptPfad.Items.Count; i++)
            Interaction.SaveSetting(Producer, RegSection, NewPath + i, cbHauptPfad.Items[i].ToString());

         // Name ASM
         ComboSortierer(cbNewNameAsm);
         for (int i = 0; i < cbNewNameAsm.Items.Count; i++)
            Interaction.SaveSetting(Producer, RegSection, NewNameAsm + i, cbNewNameAsm.Items[i].ToString());

         // Name Teil
         ComboSortierer(cbNewNamePart);
         for (int i = 0; i < cbNewNamePart.Items.Count; i++)
            Interaction.SaveSetting(Producer, RegSection, NewNamePart + i, cbNewNamePart.Items[i].ToString());

         // Suche
         ComboSortierer(cbSuchen);
         for (int i = 0; i < cbSuchen.Items.Count; i++)
            Interaction.SaveSetting(Producer, RegSection, NewNameSearch + i, cbSuchen.Items[i].ToString());

         // Ersetzen
         ComboSortierer(cbErsetzen);
         for (int i = 0; i < cbErsetzen.Items.Count; i++)
            Interaction.SaveSetting(Producer, RegSection, NewNameReplace + i, cbErsetzen.Items[i].ToString());

         // Muster
         Interaction.SaveSetting(Producer, RegSection, NewNameTemplate, cbMuster.SelectedIndex.ToString());

         // HighLightSet
         mHLSgrün?.Clear();
         mHLSgrün?.Delete();

         mHLSrot?.Clear();
         mHLSrot?.Delete();

         interaction.StatusBarText = "";
         interaction.Stop();

         BGkopierenFormClosed?.Invoke(this);
      }

      private void ChkSkipDrawing_CheckedChanged(object sender, EventArgs e)
      {
         TreeLV.BuildList();
      }

      private void ChkOpenVisible_CheckedChanged(object sender, EventArgs e)
      {
         CheckBox cb = (CheckBox)sender;
         Globals.OPENVISIBLE = cb.Checked;
         BGkopierenC.Initialization.SetOpenVisible(cb.Checked);
      }

      private void NeuerPfadHandler(object sender, EventArgs e)
      {
         // hier kann eine CheckBox oder eine ComboBox als sender ankommen, aber nur ComboBox bearbeiten
         if (sender is ComboBox cb)
            mToolTip?.SetToolTip(cb, cb.Text);

         // fängt die Events der Steuerelemente, die den neuen Pfad beeinflussen
         foreach (Struktur str in GetAllStrukturen())
            PutNewPath(str);

         // nach Duplikaten suchen
         CheckTreeForDuplicates();
      }

      private void CbHauptPfad_SelectedIndexChanged(object sender, EventArgs e)
      {
         ComboBox cb = (ComboBox)sender;
         mTopFolderOption = (TopFolderOptionEnum)cb.SelectedIndex;

         if (mTopFolderOption == frmBGKopierenC.TopFolderOptionEnum.kHauptpfad)
         {
            chkSubFoldersFromSettings.Enabled = true;
            cbHauptPfad.Enabled = true;
            btnPath.Enabled = true;
         }

         else if (mTopFolderOption == frmBGKopierenC.TopFolderOptionEnum.kArbeitsbereich)
         {
            chkSubFoldersFromSettings.Enabled = true;
            cbHauptPfad.Enabled = false;
            btnPath.Enabled = false;
         }

         else if (mTopFolderOption == frmBGKopierenC.TopFolderOptionEnum.kObersteBaugruppe)
         {
            chkSubFoldersFromSettings.Enabled = true;
            cbHauptPfad.Enabled = false;
            btnPath.Enabled = false;
         }

         else if (mTopFolderOption == frmBGKopierenC.TopFolderOptionEnum.kOrdnerstrukturBehalten)
         {
            chkSubFoldersFromSettings.Enabled = false;
            cbHauptPfad.Enabled = true;
            btnPath.Enabled = true;
         }
      }

      private void CbMuster_SelectedIndexChanged(object sender, EventArgs e)
      {
         ComboBox cb = (ComboBox)sender;

         MusterDefinition m = Settings.MusterDefs.Find(def => def.Name == cb.Text);
         if (m != null)
         {
            if (cbNewNameAsm.Enabled) cbNewNameAsm.Text = m.MusterAsm;
            if (cbNewNamePart.Enabled) cbNewNamePart.Text = m.MusterPart;
         }
      }

      private void ChkWriteUrsprung_CheckedChanged(object sender, EventArgs e)
      {
         CheckBox cb = (CheckBox)sender;
         if (cb.Checked && string.IsNullOrEmpty(Settings.UrsprungProp))
            MessageBox.Show("In den Einstellungen ist kein Name für das UrsprungProp gesetzt.", Globals.PRODUCER, MessageBoxButtons.OK, MessageBoxIcon.Information);
      }

      private void ChkHervorheben_CheckedChanged(object sender, EventArgs e)
      {
         // Zeichnet den TreeLV neu um die Suche hervozuheben
         TreeLV.Refresh();
      }

      private void CbSuchen_TextChanged(object sender, EventArgs e)
      {
         // Zeichnet den TreeLV neu um die Suche hervozuheben
         if (chkHervorheben.Checked) TreeLV.Refresh();
      }

      private void ChkHervorheben_MouseDown(object sender, MouseEventArgs e)
      {
         // ContextMenü für Hervorheben
         CheckBox cb = (CheckBox)sender;
         if (cb.Checked && (e.Button == MouseButtons.Right))
            contxtHervorheben.Show(cb, 0, 20);
      }

      private void ToolStripMenuItem_Click(object sender, EventArgs e)
      {
         // Hervorgehobene markieren / unmarkieren
         ToolStripMenuItem tsm = (ToolStripMenuItem)sender;
         CheckState chk = (CheckState)tsm.Tag;  // CheckState aus Tag holen
         foreach (Struktur str in GetAllStrukturen())
         {
            if (str.IsSearchResult) str.CheckState = chk;
            TreeLV.RefreshObject(str);
         }
      }

      private void GroupBoxNewName_Resize(object sender, EventArgs e)
      {
         // resize markiert die ComboBoxen; das soll nicht sein
         // https://stackoverflow.com/questions/786119/editbox-portion-of-combobox-gets-selected-automatically
         GroupBox box = (GroupBox)sender;
         foreach (var cb in box.Controls.OfType<ComboBox>())
         {
            if (!cb.Focused)
               cb.SelectionLength = 0;

         }
      }

      private void LoadSettingsFromReg()
      {
         // read previous settings from reg
         // oder GetSetting selber schreiben http://csharpsamplecoding.blogspot.com/2013/06/c-equivalent-to-function-getsetting-in.html
         // oder SaveSetting https://www.codeproject.com/Articles/16274/Saving-Registry-Settings

         // Boolean https://docs.microsoft.com/de-de/dotnet/api/system.convert.toboolean?view=net-5.0#System_Convert_ToBoolean_System_String_

         int FormXPos, FormYPos;
         FormXPos = Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, WindowXPos, "100"));
         FormYPos = Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, WindowYPos, "250"));
         this.Location = new System.Drawing.Point(FormXPos, FormYPos);

         // 0 = False / 1 = True
         // chkPathFromProject.Checked = CBool(GetSetting(Producer, RegSection, OptionProjectPath, "0"))
         chkSubFoldersFromSettings.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSubfolders, "0")));
         chkSkipDrawing.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSkipDrawing, "0")));
         chkRelativDrawing.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionRelativDrawing, "0")));
         chkWriteUrsprung.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionUrsprung, "0")));
         chkOnlyCopy.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionOnlyCopy, "0")));
         chkSelBauGruppe.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelAsm, "0")));
         chkSelSchweissBauGruppe.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelWAsm, "0")));
         chkSelCCTeil.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelCC, "0")));
         chkSelBauTeil.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelPart, "0")));
         chkSelBlech.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelSM, "0")));
         chkSelBibTeil.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelLib, "0")));
         chkSelKaufTeil.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelKaufteil, "0")));
         chkSelPhantom.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionSelPhantom, "0")));
         chkHervorheben.Checked = Convert.ToBoolean(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionHervorheben, "0")));

         cbPfadOption.SelectedIndex = Convert.ToInt32(Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, OptionTopFolder, "1")));

         tbStartCounterAsm.Text = Interaction.GetSetting(Producer, RegSection, StartCounterAsm, "");
         tbStartCounterPart.Text = Interaction.GetSetting(Producer, RegSection, StartCounterPart, "");

         // Pfad
         List<string> tempList = new List<string>();
         for (int i = 0; i <= MaxCombo; i++)
         {
            string temp = Interaction.GetSetting(Producer, RegSection, NewPath + i, "");
            // If Not String.IsNullOrEmpty(temp) Then 
            tempList.Add(temp);
         }
         cbHauptPfad.Items.AddRange(tempList.ToArray());
         if (cbHauptPfad.Items.Count > 0)
            cbHauptPfad.SelectedIndex = 0;

         // Name ASM
         tempList.Clear();
         for (int i = 0; i <= MaxCombo; i++)
         {
            string temp = Interaction.GetSetting(Producer, RegSection, NewNameAsm + i, "");
            // If Not String.IsNullOrEmpty(temp) Then 
            tempList.Add(temp);
         }
         cbNewNameAsm.Items.AddRange(tempList.ToArray());
         if (cbNewNameAsm.Items.Count > 0)
            cbNewNameAsm.SelectedIndex = 0;

         // Name Teil
         tempList.Clear();
         for (int i = 0; i <= MaxCombo; i++)
         {
            string temp = Interaction.GetSetting(Producer, RegSection, NewNamePart + i, "");
            // If Not String.IsNullOrEmpty(temp) Then 
            tempList.Add(temp);
         }
         cbNewNamePart.Items.AddRange(tempList.ToArray());
         if (cbNewNamePart.Items.Count > 0)
            cbNewNamePart.SelectedIndex = 0;

         // Suche
         tempList.Clear();
         for (int i = 0; i <= MaxCombo; i++)
         {
            string temp = Interaction.GetSetting(Producer, RegSection, NewNameSearch + i, "");
            // If Not String.IsNullOrEmpty(temp) Then 
            tempList.Add(temp);
         }
         cbSuchen.Items.AddRange(tempList.ToArray());
         if (cbSuchen.Items.Count > 0)
            cbSuchen.SelectedIndex = 0;

         // Ersetzen
         tempList.Clear();
         for (int i = 0; i <= MaxCombo; i++)
         {
            string temp = Interaction.GetSetting(Producer, RegSection, NewNameReplace + i, "");
            // If Not String.IsNullOrEmpty(temp) Then 
            tempList.Add(temp);
         }
         cbErsetzen.Items.AddRange(tempList.ToArray());
         if (cbErsetzen.Items.Count > 0)
            cbErsetzen.SelectedIndex = 0;

         // Muster
         Settings.MusterDefs.ForEach(m => cbMuster.Items.Add(m.Name));
         //int index = Convert.ToInt32(Interaction.GetSetting(Producer, RegSection, NewNameTemplate, "0"));  // erst mal noch nicht setzten weil das sonst alles andere überschreibt
         //if (cbMuster.Items.Count >= index) cbMuster.SelectedIndex = index;

      }

      private void InitializeToolTip()
      {
         // ToolTip initialisieren
         mToolTip = new ToolTip();
         mToolTip.Active = true;
         mToolTip.InitialDelay = 300;
         mToolTip.AutoPopDelay = 20000;
         mToolTip.ReshowDelay = 200;

         mToolTip.SetToolTip(btnSelCheck, "Alle Objekte entsprechend Filter auswählen");
         mToolTip.SetToolTip(btnSelUncheck, "Alle Objekte entsprechend Filter abwählen");
         mToolTip.SetToolTip(btnRename, "Neue Namen erstellen");
         mToolTip.SetToolTip(btnReplace, "Neue Namen erstellen");
         mToolTip.SetToolTip(btnStart, "Ausgewählte Dateien kopieren");
         mToolTip.SetToolTip(btnPath, "Neuen Hauptpfad bestimmen");
         mToolTip.SetToolTip(pbRenameAsm, "Ausgewählte Baugruppen umbenennen");
         mToolTip.SetToolTip(pbRenamePart, "Ausgewählte Bauteile umbenennen");
         mToolTip.SetToolTip(chkSkipDrawing, "Zeichnungen überspringen");
         mToolTip.SetToolTip(chkWriteUrsprung, "iProperty erstellen, das den Pfad der ursprünglichen Quelle enthält");
         mToolTip.SetToolTip(chkOnlyCopy, "Objekte kopieren, aber nicht mit aktueller Baugruppe verknüpfen");
         mToolTip.SetToolTip(chkRelativDrawing, "Ordnerstruktur für Zeichnungen beibehalten");
         mToolTip.SetToolTip(chkHervorheben, "Kennzeichnet die Suchergebnisse in der Liste\nRechtsklick zum Markieren der Suchergebnisse");
         mToolTip.SetToolTip(cbMuster, "Voreinstellungen aus ini");
         mToolTip.SetToolTip(cbHauptPfad, cbHauptPfad.Text);

         mToolTip.SetToolTip(chkSelBauGruppe, "Baugruppen");
         mToolTip.SetToolTip(pbBauGruppe, "Baugruppen");
         mToolTip.SetToolTip(chkSelSchweissBauGruppe, "SchweissBaugruppen");
         mToolTip.SetToolTip(pbSchweissBauGruppe, "SchweissBaugruppen");
         mToolTip.SetToolTip(chkSelBauTeil, "Bauteile");
         mToolTip.SetToolTip(pbBauteil, "Bauteile");
         mToolTip.SetToolTip(chkSelBlech, "Blechteile");
         mToolTip.SetToolTip(pbBlech, "Blechteile");
         mToolTip.SetToolTip(chkSelBlech, "Blechteile");
         mToolTip.SetToolTip(chkSelCCTeil, "Inhaltscenterteile");
         mToolTip.SetToolTip(pbCCTeil, "Inhaltscenterteile");
         mToolTip.SetToolTip(chkSelBibTeil, "Bibliotheksteile");
         mToolTip.SetToolTip(pbBibTeil, "Bibliotheksteile");
         mToolTip.SetToolTip(chkSelKaufTeil, "Kaufteile ignorieren");
         mToolTip.SetToolTip(pbKaufTeil, "Kaufteile ignorieren");
         mToolTip.SetToolTip(chkSelPhantom, "Phantomteile ignorieren");
         mToolTip.SetToolTip(pbPhantom, "Phantomteile ignorieren");

         mToolTip.SetToolTip(pbInfo, "[C0+1:3|iam]\tZähler Beginn bei 0, Schrittweite 1, dreistellig, Auslöser iam\n" +
                                     "[C4+2:3|ipt]\tZähler Beginn bei 4, Schrittweite 2, dreistellig, Auslöser ipt\n" +
                                     "[<C2>0+1:3|iam]\tZähler mit ID <C2>, Beginn bei 0, Schrittweite 1, dreistellig, Auslöser iam\n" +
                                     "[<C1>0+1:3|ipt<C2>] Zähler mit ID <C1> wird von <C2> wieder auf Startwert zurückgesetzt\n" +
                                     "[N]\tAlter Name\n" +
                                     "[N3]\tdrittes Zeichen des alten Namens\n" +
                                     "[N2,5]\t5 Zeichen Start bei 2\n" +
                                     "[N2-]\tbeginnend beim 2. Zeichen alle bis zum Ende\n");

         mToolTip.SetToolTip(chkSubFoldersFromSettings, "Relativer Unterordner aus den Einstellungen verwenden\n" +
                                                        "Baugruppe: " + Settings.PfadBaugruppe + "\n" +
                                                        "Bauteil: " + Settings.PfadBauTeil + "\n" +
                                                        "Bibliothek: " + Settings.PfadBibliothek + "\n" +
                                                        "Inhaltscenter: " + Settings.PfadCC);

         mToolTip.SetToolTip(tbStartCounterAsm, "Startzähler für Baugruppen, überschreibt den Zähler <C10> im Muster\nRechtsklick um Explorer zu öffnen");
         mToolTip.SetToolTip(tbStartCounterPart, "Startzähler für Bauteile, überschreibt den Zähler <C20> im Muster\nRechtsklick um Explorer zu öffnen");
      }

      private Struktur GetStrukturFromObject(object x)
      {
         // Gibt die Struktur zurück weil x ja Struktur oder TreeChild sein kann
         // könnte man für OLVListItem als Input erweitern

         Struktur result = null;
         if (x is StrukturProxy sc)
            //result = sc.ChildStruktur;
            result = sc;
         else if (x is Struktur s)
            result = s;
         //else if (x is TreeChild tc)
         //   result = tc.ChildStruktur;

         return result;
      }

      private void ComboSortierer(ComboBox Combo)
      {
         // ComboBoxen sortieren
         // der aktuellste Eintrag ist immer Index 0 und wird beim Öffnen wieder im Feld angezeigt

         List<string> items = new List<string>();

         if (Combo.Items.Count > 0)
         {
            foreach (var i in Combo.Items)
               items.Add(i.ToString());

            // erst mal schauen ob der Text schon in der Liste vorhanden ist
            bool treffer = items.Contains(Combo.Text);
            if (treffer)
            {
               int pos = items.FindIndex(x => x.ToString() == Combo.Text);

               if (pos > 0)
               {
                  // Eintrag entfernen
                  items.RemoveAt(pos);
                  // oben wieder einfügen
                  items.Insert(0, Combo.Text);
               }
            }
            else

               // If Not String.IsNullOrEmpty(Combo.Text) Then
               if (items.Count > MaxCombo)
            {
               // letztes Element rausschmeißen
               items.RemoveAt(items.Count - 1);
               // neues Element oben anfügen
               items.Insert(0, Combo.Text);
            }
            else
               items.Insert(0, Combo.Text);
         }
         else
            // If Not String.IsNullOrEmpty(Combo.Text) Then 
            items.Add(Combo.Text);

         // sortierte items in Combo eintragen
         Combo.Items.Clear();
         Combo.Items.AddRange(items.ToArray());
      }

      private Image GetThumb(Inventor.Document selectedDoc)
      {
         // von PLMpanel
         // geht nur als Addin
         Image result = null;
         try
         {
            stdole.IPictureDisp thumb = null;
            int hnd = 0;
            int i = 0;
            do
            {
               thumb = selectedDoc.Thumbnail;
               hnd = thumb.Handle;
               i += 1;
            }
            while (hnd < 0 || i > 99);

            // Die obige Schleife kommt von hier: https://modthemachine.typepad.com/my_weblog/2012/05/thumbnail-viewer-component-on-a-64-bit-system.html
            // weil manchmal ging es und dann mal wieder nicht
            // There’s also some funny code in the example above that’s a workaround to a problem I found while testing.  When testing, it would periodically 
            // fail to do the conversion.  The failure seemed random with a “A generic error occurred in GDI+” failure.  I accidentally discovered that the 
            // failure was occurring whenever the Windows handle being provided by the IPictureDisp object was negative.  The workaround I put in the code above
            // keeps getting an new IPictureDisp until the handle is a positive number.  I stress tested this through several thousand iterations and the most
            // it ever looped to get a positive number was 10, so I think the chance of this being an endless loop is too small to worry about.  About 85% the
            // first return is positive, another 10% took two calls, and the remaining 5% is 3 or more calls.  I believe the cause of this problem is that the
            // number is actually an unsigned int, but it’s being treated as a regular int which results in a negative number for large numbers.  Anyway, this
            // seems to work around the problem.
            result = clsIconConverter.PictureToImage(thumb);
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler GetThumb: " + ex.Message);
         }
         return result;
      }

      internal static string GetRelativePath(string fromPath, string toPath)
      {
         // Quelle https://stackoverflow.com/questions/275689/how-to-get-relative-path-from-absolute-path
         if (string.IsNullOrEmpty(fromPath))
            throw new ArgumentNullException("fromPath");

         if (string.IsNullOrEmpty(toPath))
            throw new ArgumentNullException("toPath");

         Uri fromUri = new Uri(AppendDirectorySeparatorChar(fromPath));
         Uri toUri = new Uri(AppendDirectorySeparatorChar(toPath));

         if (fromUri.Scheme != toUri.Scheme)
            return toPath;

         Uri relativeUri = fromUri.MakeRelativeUri(toUri);
         string relativePath = Uri.UnescapeDataString(relativeUri.ToString());

         if (string.Equals(toUri.Scheme, Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase))
            relativePath = relativePath.Replace(System.IO.Path.AltDirectorySeparatorChar, System.IO.Path.DirectorySeparatorChar);

         return relativePath;

         string AppendDirectorySeparatorChar(string path) // lokale Funktion
         {
            if (!System.IO.Path.HasExtension(path) && !path.EndsWith(System.IO.Path.DirectorySeparatorChar.ToString()))
               return path + System.IO.Path.DirectorySeparatorChar;

            return path;
         }
      }

      private void CleanUpFiles()
      {
         try
         {
            Documents docs = Globals.InventorApplication.Documents;
            if (docs.Count > 0)
            {
               Debug.WriteLine($"CleanUpFiles before count: {docs.Count}");

               // alle unsichtbaren Zeichnungen schließen
               // alle unsichtbaren Baugruppen durchlaufen und schließen, falls diese noch in übergeordneten BGs verbaut sind werden sie eh nicht gschlossen
               // alle unsichtbaren Bauteile schließen
               // haut noch nicht ganz hin weil nicht alle relevanten Dateien geschlossen werden -> evt Schleife 2-3 mal ausführen

               Document doc = null;

               for (int j = 0; j < Settings.CleanUp; j++)  // Schleife mehrfach durchlaufen weil ansonsten nicht alle Teile geschlossen werden, vermutlich werden die Referenzen nicht schnell genug entfernt
               {

                  // unsichtbare Zeichnungen schließen
                  for (int i = 1; i <= docs.Count; i++)
                  {
                     doc = docs[i];
                     Debug.WriteLine($" CleanUpFiles Doc: {doc.DisplayName} | Sichtbar: {doc.Views.Count}");

                     if (doc.Views.Count == 0 && doc.DocumentType == DocumentTypeEnum.kDrawingDocumentObject)
                        doc.Close(true);
                  }
                  doc = null;

                  // unsichtbare BGs schließen
                  for (int i = 1; i <= docs.Count; i++)
                  {
                     doc = docs[i];

                     if (doc.Views.Count == 0 && doc.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
                        doc.Close(true);
                  }
                  doc = null;

                  // unsichtbare Teile schließen
                  for (int i = 1; i <= docs.Count; i++)
                  {
                     doc = docs[i];
                     if (doc.Views.Count == 0 && doc.DocumentType == DocumentTypeEnum.kPartDocumentObject)
                        doc.Close(true);
                  }
               }

               Debug.WriteLine($"CleanUpFiles after count: {docs.Count}");
            }
         }
         catch (Exception ex) { Debug.WriteLine("Fehler CleanUpFiles: " + ex.Message); }
      }

      private void SetRegBlocker()
      {
         // setzt einen Marker in der Reg der von AutomatischeAnzahlProp von Steinhardt abgefragt wird ob die Anzahl geschrieben wird oder nicht
         // beim Kopieren soll die Anzahl nicht geschrieben werden
            Interaction.SaveSetting(Producer, RegSection, KopierenAktiv, "1");
       }

      private void UnsetRegBlocker()
      {
         // setzt einen Marker in der Reg der von AutomatischeAnzahlProp von Steinhardt abgefragt wird ob die Anzahl geschrieben wird oder nicht
         // beim Kopieren soll die Anzahl nicht geschrieben werden
         Interaction.SaveSetting(Producer, RegSection, KopierenAktiv, "0");
      }

      #endregion

      #region DebugButtons

      private void BtnCheckDuplicates_Click(object sender, EventArgs e)
      {
         CheckTreeForDuplicates();
         TreeLV.BuildList();
      }

      private void BtnTopLevel_Click(object sender, EventArgs e)
      {
         // ist nur zum Debuggen von top um Infos von sämtlichen Kindern anzuzeigen
         Struktur top = (StrukturProxy)TreeLV.GetModelObject(0);
         Debug.WriteLine($"Debug AllStruktsFromTopLevel: {top.DisplayName} [{top.AllStruktsFromTopLevel.Count}]");
         //top.AllStruktsFromTopLevel.ForEach(str => Debug.WriteLine($"   {str.DisplayName}         Typ: {str.GetType().Name}"));
         foreach (Struktur str in top.AllStruktsFromTopLevel)
         {
            Debug.Write($"  {str.GetType().Name}");
            if (str is StrukturProxy sc)
            {
               Debug.WriteLine($"   {sc.DisplayName} ({sc.Separieren})");//   Status: {sc.StatusText} ==> ParentStruktur: {sc.ParentStruktur.DisplayName}");
               Debug.WriteLine($"                  ID: {sc.ID}");
               Debug.WriteLine($"                  ParentStruktur: {sc.ParentStruktur?.DisplayName}  {sc.ParentStruktur?.ID}");
               Debug.WriteLine($"                  Parents: {sc.Parents.Count}");
               sc.Parents.ForEach(p => Debug.WriteLine($"                  Parent: {p.DisplayName}"));
               Debug.WriteLine($"                  Children: {sc.Children.Count}");
               sc.Children.ForEach(c => Debug.WriteLine($"                  Child: {c.DisplayName}"));
            }
            else if (str is Struktur s)
               Debug.WriteLine($"        {s.DisplayName} ({s.Separieren}) {s.ID}");  // #{s.ID}#
         }
         TreeLV.BuildList();
      }

      private void BtnDbgStop_Click(object sender, EventArgs e)
      {
         // ist nur zum Debuggen von top um Infos von sämtlichen Kindern anzuzeigen
         Struktur top = (Struktur)TreeLV.GetModelObject(0);
      }

      private void BtnDbgAllTree_Click(object sender, EventArgs e)
      {
         // Das klappt nocht nicht so wie ich es will

         StrukturProxy sc = (StrukturProxy)TreeLV.GetModelObject(0);

         Debug.WriteLine($"{sc.DisplayName} ({sc.Separieren}) {sc.StrukturChildID} {Information.TypeName(sc)}");//   Status: {sc.StatusText} ==> ParentStruktur: {sc.ParentStruktur.DisplayName}");
         Debug.WriteLine($"   ID: {sc.ID}");
         Debug.WriteLine($"   ParentStruktur: {sc.ParentStruktur?.DisplayName}  {sc.ParentStruktur?.ID}");
         Debug.WriteLine($"   Parents:  {sc.Parents?.Count}");
         Debug.WriteLine($"   Children: {sc.Children.Count}");

         DebugAllTree(sc);

      }

      private void DebugAllTree(StrukturProxy str)
      {

         foreach (StrukturProxy sc in str.StrukturChildren)
         {
            Debug.WriteLine($"{sc.DisplayName} ({sc.Separieren}) {sc.StrukturChildID} {Information.TypeName(sc)}");//   Status: {sc.StatusText} ==> ParentStruktur: {sc.ParentStruktur.DisplayName}");
            Debug.WriteLine($"   ID: {sc.ID}");
            Debug.WriteLine($"   ParentStruktur: {sc.ParentStruktur?.DisplayName}  {sc.ParentStruktur?.ID}");
            Debug.WriteLine($"   Parents:  {sc.Parents?.Count}");
            Debug.WriteLine($"   Children: {sc.Children.Count}");

            if (sc.HasChildren)
               sc.StrukturChildren.ForEach(scc => DebugAllTree(scc));
         }
      }

      private void BtnDbgSelected_Click(object sender, EventArgs e)
      {
         if (TreeLV.SelectedObjects.Count == 1)
         {
            OLVListItem item = TreeLV.SelectedItem;
            if (item.RowObject is StrukturProxy sc)
            {
               Debug.WriteLine($"Selected Object: {sc.DisplayName}");
               Debug.WriteLine($"   Parents:  {sc.Parents?.Count}");
               Debug.WriteLine($"   Children: {sc.Children.Count}");
               Debug.WriteLine($"   AllStrukts: {sc.AllStruktsFromTopLevel.Count}");
            }
         }
         else return;
      }

      private void BtnDbgSeparieren_Click(object sender, EventArgs e)
      {
         StrukturProxy topNode = (StrukturProxy)TreeLV.GetModelObject(0);
         foreach (StrukturProxy sc in topNode.AllStrukturProxies)
         {
            if (sc.Separieren) sc.Separiere();
         }

         TreeLV.BuildList();
      }

      private void BtnDbgCntAsm_Click(object sender, EventArgs e)
      {
         // NameManager anlegen
         NewNameManager nameMgr = new NewNameManager(cbNewNameAsm.Text, cbNewNamePart.Text);

         nameMgr.PutCounterStartValueFromExtern("[<C10>]", tbStartCounterAsm.Text);


      }

      private void BtnDbgCleanup_Click(object sender, EventArgs e)
      {
         // nicht mehr verwendete Dateien aufräumen
         CleanUpFiles();
      }

      private void BtnDbgExplorerKill_Click(object sender, EventArgs e)
      {
         //mProcessExplAsm?.CloseMainWindow();

         //Process[] p = Process.GetProcessesByName("explorer");

         //for (int i = 0; i < p.Length; i++)
         //{
         //   Process pro = p[i];
         //   Debug.WriteLine($"Process {i} : {pro.ProcessName}");
         //}

         //for (int i = 0; i < mExplorerProcs.Length; i++)
         //{
         //   Process pro = mExplorerProcs[i];
         //   Debug.WriteLine($"Process {i} : {pro.ProcessName} {pro.MainWindowTitle}");
         //   pro.Kill();
         //}

      }

      #endregion

      #region HighLightSet

      private void CreateHighlightSet()
      {
         try
         {
            Inventor.Color colGrün, colRot;
            colGrün = Globals.InventorApplication.TransientObjects.CreateColor(50, 255, 40, 1.0); // hellgrün
            colRot = Globals.InventorApplication.TransientObjects.CreateColor(250, 0, 20, 1.0); // rot

            if (mHLSgrün != null)
            {
               mHLSgrün.Clear();
               mHLSgrün.Delete();
            }
            mHLSgrün = mActiveAsm.CreateHighlightSet();
            mHLSgrün.Color = colGrün;

            if (mHLSrot != null)
            {
               mHLSrot.Clear();
               mHLSrot.Delete();
            }
            mHLSrot = mActiveAsm.CreateHighlightSet();
            mHLSrot.Color = colRot;
         }
         catch { }
      }

      #endregion

   }

   internal class WindowComparer : IEqualityComparer<ProcessListDemo.Window>
   {
      // https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.except?view=net-7.0
      // Prozesse vergleichen, haut aber noch nicht richtig hin
      bool IEqualityComparer<ProcessListDemo.Window>.Equals(ProcessListDemo.Window x, ProcessListDemo.Window y)
      {
         //Check whether the compared objects reference the same data.
         //if (Object.ReferenceEquals(x, y))
         //   return true;

         //Check whether any of the compared objects is null.
         if (Object.ReferenceEquals(x, null) || Object.ReferenceEquals(y, null))
            return false;

         //Check whether the products' properties are equal.
         return x.winHandle.ToString() == y.winHandle.ToString();
      }

      int IEqualityComparer<ProcessListDemo.Window>.GetHashCode(ProcessListDemo.Window obj)
      {
         //Check whether the object is null
         if (Object.ReferenceEquals(obj, null)) return 0;

         ////Get hash code for the Name ID if it is not null.
         //int hashId = obj.Id == 0 ? 0 : obj.Id.GetHashCode();

         ////Get hash code for the MainWindowTitle
         //int hashMainWindowTitle = obj.MainWindowTitle.GetHashCode();

         ////Calculate the hash code for the process.
         //return hashId ^ hashMainWindowTitle;

         return obj.winHandle.GetHashCode();
      }
   }

   internal class ProcessComparer : IEqualityComparer<Process>
   {
      // https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable.except?view=net-7.0
      // Prozesse vergleichen, haut aber noch nicht richtig hin
      bool IEqualityComparer<Process>.Equals(Process x, Process y)
      {
         //Check whether the compared objects reference the same data.
         //if (Object.ReferenceEquals(x, y))
         //   return true;

         //Check whether any of the compared objects is null.
         if (Object.ReferenceEquals(x, null) || Object.ReferenceEquals(y, null))
            return false;

         //Check whether the products' properties are equal.
         return x.Id == y.Id;
      }

      int IEqualityComparer<Process>.GetHashCode(Process obj)
      {
         //Check whether the object is null
         if (Object.ReferenceEquals(obj, null)) return 0;

         ////Get hash code for the Name ID if it is not null.
         //int hashId = obj.Id == 0 ? 0 : obj.Id.GetHashCode();

         ////Get hash code for the MainWindowTitle
         //int hashMainWindowTitle = obj.MainWindowTitle.GetHashCode();

         ////Calculate the hash code for the process.
         //return hashId ^ hashMainWindowTitle;

         return obj.Id.GetHashCode();
      }
   }
}

