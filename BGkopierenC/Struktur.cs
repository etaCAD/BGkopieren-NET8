using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.VisualBasic;
using Inventor;
using System.Windows.Forms;
using Utilities;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace BGkopierenC
{
   internal class Struktur : IEquatable<Struktur>
   {
      // evt auf StrukturElement umbenennen

      private const bool DOCSAVE = true;                  // verhindert bei 'false' dass beim Debuggen gespeichert wird
      private bool DEBUGVISIBLE = Globals.OPENVISIBLE;    // öffnet Dateien sichtbar fürs Debuggen

      //public delegate void StatusChangedEventHandler(Struktur sender);
      //public event StatusChangedEventHandler StatusChanged;    // wird ausgelöst, wenn sich der Bearbeitungsstatus ändert
      // https://docs.microsoft.com/de-de/dotnet/csharp/programming-guide/events/how-to-raise-base-class-events-in-derived-classes
      internal event EventHandler<StrukturEventArgs> StatusChanged;

      internal virtual Inventor.Application InvApp { get; private set; }
      internal virtual DesignProjectManager ProjMgr { get; private set; }
      protected List<string> mNewParents = new List<string>(); // kopierten Kindern mitteilen, dass sie neue Eltern haben
      private string mStatusText;
      private string mUrsprungPropName = ""; // Name für das iProperty Ursprung, wird über Settings zugewiesen
      private List<string> mStatusCollection = new List<string>();
      private bool mKopieWiederverwenden = false;

      public enum DocumentTypeEnum : int
      {
         kNone = 0, // evt für nicht gespeicherte Docs
         kBauteil,
         kBlech,
         kCCTeil,
         kBaugruppe,
         kSchweissBaugruppe,
         kBibliothek,
         kiPart = 18,         // nachträglich eingefügt, daher 18 damit es mit der Reihenfolge in der ImageList übereinstimmt
         kiPartFactory = 19   // nachträglich eingefügt
                              // Kauf- und Phanthomteile werden als separate Eigenschaften behandelt
      }

      [Flags]
      public enum DrawingTypeEnum : int
      {
         kNone = 1,
         kSingleDwg = 2,
         kSingleIdw = 4,
         kMultiDwg = 8,
         kMultiIdw = 16
      }

      public enum StatusInfo : int
      {
         // für das StatusIcon
         EmptyStatusEnum,
         OKStatusEnum,
         ErrorStatusEnum,
         WaitStatusEnum,
         CheckedStatusEnum,
         UncheckedStatusEnum,
         FileMissingEnum,
         AchtungEnum
      }

      public Struktur(Document Document, bool zeichnungsSuche) : this(Document, zeichnungsSuche, false, new List<string>()) { }

      public Struktur(Document Document, bool zeichnungsSuche, List<string> Selection) : this(Document, zeichnungsSuche, false, Selection) { } // mit Selection

      public Struktur(Document Document, bool zeichnungsSuche, bool TopLevelAssembly) : this(Document, zeichnungsSuche, TopLevelAssembly, new List<string>()) { }

      internal Struktur(Document Document, bool zeichnungsSuche, bool TopLevelAssembly, List<string> Selection)
      {
         if (Document == null) throw new ArgumentNullException("Document darf nicht null sein.");
         //if (TopLevelAssembly && Selection.Count > 0) throw new ArgumentException("TopLevelAssembly = true und Selection.Count > 0 ist nicht vorgesehen.");

         Debug.WriteLine("New Struktur für: " + Document.DisplayName);

         try
         {
            SourceDocument = Document;

            // evt prüfen ob Doc überhaupt gespeichert ist

            string id = Guid.NewGuid().ToString();
            ID = id.Substring(id.Length - 5, 5); // da reichen 5 Stellen, sonst wirds zu unübersichtlich

            SourceFullFileName = Document.FullFileName;
            DisplayName = Document.DisplayName;
            InvApp = (Inventor.Application)Document.Parent;
            ProjMgr = InvApp.DesignProjectManager;
            DocumentTypEnum = GetDocTypeEnum(Document);

            // ZusatzProps lesen
            if (Settings.ZusatzProps.Count > 0)
            {
               clsiProperties iProps = new clsiProperties(Document, false);

               foreach (string s in Settings.ZusatzProps)
               {
                  ZusatzProp zProp = new ZusatzProp(s);
                  Property prop = null;
                  iProps.GetProperty(s, ref prop);
                  if (prop != null)
                     zProp.Wert = (object)prop.Value;
                  ZusatzProps.Add(zProp);
               }
               iProps = null;
            }

            // Pfad für iPartmember festlegen
            if (DocumentTypEnum == DocumentTypeEnum.kiPart)
            {
               PartDocument partDoc = (PartDocument)SourceDocument;
               string[] tempPath = partDoc.ComponentDefinition.iPartMember.ParentFactory.MemberCacheDir.Split(System.IO.Path.DirectorySeparatorChar);
               if (tempPath.Length > 0)
                  SubPfadFüriPartMember = tempPath.Last();
            }

            // Status initialisieren
            //Status = StatusInfo.EmptyStatusEnum;
            StatusText = string.Empty;
            //ErrorOccurred = false;

            // StartWerte initialisieren könnte man auch direkt beim Property machen
            //CopyBaseFileName = "";
            //CopyBaseNameAlreadyExists = false;
            //CopyBaseNameHasBadChars = false;
            //BrowserOrder = 0;

            // Zeichnungen suchen
             ZeichnungSuchen = zeichnungsSuche;
            if (zeichnungsSuche)
            {
               // Zeichnungen suchen
               // geht evt. über Everything schneller https://www.voidtools.com/support/everything/sdk/csharp/
               DwgPaths = System.IO.Directory.GetFiles(WorkSpacePath, SourceFileNameWithoutExt + ".dwg", SearchOption.AllDirectories);
               IdwPaths = System.IO.Directory.GetFiles(WorkSpacePath, SourceFileNameWithoutExt + ".idw", SearchOption.AllDirectories);

               DwgPaths = DwgPaths.Concat(System.IO.Directory.GetFiles(WorkSpacePath, SourceFileNameWithoutExt + "++*.dwg", SearchOption.AllDirectories)).ToArray();
               IdwPaths = IdwPaths.Concat(System.IO.Directory.GetFiles(WorkSpacePath, SourceFileNameWithoutExt + "++*.idw", SearchOption.AllDirectories)).ToArray();
               // Pfade mit OldVersions entfernen
               // https://stackoverflow.com/questions/496896/how-to-delete-an-element-from-an-array-in-c-sharp
               DwgPaths = DwgPaths.Where(val => !val.Contains("OldVersions")).ToArray();
               IdwPaths = IdwPaths.Where(val => !val.Contains("OldVersions")).ToArray();

               if (DwgPaths.Length > 0 || IdwPaths.Length > 0)
               {
                  if (DwgPaths.Length == 1)
                     DrawingImageEnum |= DrawingTypeEnum.kSingleDwg;
                  if (IdwPaths.Length == 1)
                     DrawingImageEnum |= DrawingTypeEnum.kSingleIdw;
                  if (DwgPaths.Length > 1)
                     DrawingImageEnum |= DrawingTypeEnum.kMultiDwg;
                  if (IdwPaths.Length > 1)
                     DrawingImageEnum |= DrawingTypeEnum.kMultiIdw;
               }
               else
                  DrawingImageEnum = DrawingTypeEnum.kNone;
            }
            else
            {
               DrawingImageEnum = DrawingTypeEnum.kNone;
               if (HasDWG)
                  DrawingImageEnum = DrawingTypeEnum.kSingleDwg;
               if (HasIDW)
                  DrawingImageEnum = DrawingTypeEnum.kSingleIdw;
               if (HasDWG & HasIDW)
                  DrawingImageEnum = DrawingTypeEnum.kSingleDwg | DrawingTypeEnum.kSingleIdw;
            }

            // Baugruppenstruktur bei TopLevelAssembly aufbauen
            // Das ist nur eine flache Struktur, in der aber alle Teile und Gruppen vorkommen
            // jedes Teil kennt seine Eltern und jede Baugruppe kennt seine Kinder
            if (TopLevelAssembly)
            {
               Parents = null;
               Anzahl = 1;

               AssemblyDocument topAsm = (AssemblyDocument)Document;
               List<Struktur> allStructs = new List<Struktur>();
               foreach (Document d in topAsm.AllReferencedDocuments)
                  allStructs.Add(new Struktur(d, zeichnungsSuche));

               // Anzahl der Occurrences zählen
               AssemblyComponentDefinition compDef = topAsm.ComponentDefinition;
               foreach (Struktur str in allStructs)
                  str.Anzahl = compDef.Occurrences.AllReferencedOccurrences[str.SourceDocument].Count;

               // Kinder von TopAsm zuordnen
               foreach (Document topAsmMember in topAsm.ReferencedDocuments)
               {
                  Struktur s = null;
                  s = allStructs.Find(f => f.SourceFullFileName == topAsmMember.FullFileName);
                  if (s != null)
                     this.AddChild(s);
                  AlignChildrenWithBrowserOrder(this);  // da gibt es manchmal einen Fehler
               }

               //allStructs.Add(this); // jetzt TopLevelAsm zufügen damit es bei den Eltern gefunden werden kann; dann kann man topAsm auch ausklappen

               // Baugruppenstruktur aufbauen
               try
               {
                  foreach (Struktur str in allStructs)
                  {
                     //Debug.WriteLine("Struktur.New (Baugruppenstruktur aufbauen) Doc: " + str.DisplayName);

                     // Kinder zuordnen für Baugruppen und abgegl. Komponenten
                     if (str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject ||
                         str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kPartDocumentObject)
                     {
                        foreach (Document childDoc in str.SourceDocument.ReferencedDocuments)
                        {
                           Struktur s = null;
                           s = allStructs.Find(f => f.SourceFullFileName == childDoc.FullFileName);
                           if (s != null)
                              str.AddChild(s);
                        }
                        // Kinder nach Browserreihenfoge sortieren
                        AlignChildrenWithBrowserOrder(str);
                        // geordnete TreeKinder erstellen
                        //str.Children.ForEach(child => str.TreeChildren.Add(new TreeChild(str, child)));
                        //str.Children.ForEach(child => str.StrukturChildren.Add(new StrukturChild(str, child)));
                     }


                     //   // den BGs ihre Kinder zuordnen
                     //   if (str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)
                     //{
                     //   AssemblyDocument asmDoc = (AssemblyDocument)str.SourceDocument;
                     //   foreach (Document childDoc in asmDoc.ReferencedDocuments)
                     //   {
                     //      Struktur s = null;
                     //      s = allStructs.Find(f => f.SourceFullFileName == childDoc.FullFileName);
                     //      if (s != null)
                     //         str.AddChild(s);
                     //   }
                     //   // Kinder nach Browserreihenfoge sortieren
                     //   AlignChildrenWithBrowserOrder(str);
                     //   // geordnete TreeKinder erstellen
                     //   str.Children.ForEach(child => str.TreeChildren.Add(new TreeChild(child)));
                     //}
                     //else if (str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kPartDocumentObject) // abgeleitete Komponente
                     //{
                     //   PartDocument partDoc = (PartDocument)str.SourceDocument;
                     //   partDoc.AllReferencedDocuments
                     //}
                  }
               }
               catch (Exception ex) { Debug.WriteLine("Fehler Struktur.New (Baugruppenstruktur aufbauen): " + ex.Message); }

               // Eltern zuweisen
               try
               {
                  allStructs.Add(this); // jetzt TopLevelAsm zufügen damit es bei den Eltern gefunden werden kann
                  foreach (Struktur str in allStructs)
                  {
                     foreach (Document parentDoc in str.SourceDocument.ReferencingDocuments)
                     {
                        Debug.WriteLine("  parentDoc: " + parentDoc.DisplayName);
                        Struktur s = null;
                        s = allStructs.Find(f => f.SourceFullFileName == parentDoc.FullFileName);
                        if (s != null)
                           str.AddParent(s);
                     }
                  }
               }
               catch (Exception ex) { Debug.WriteLine("Fehler Struktur.New (Eltern zuweisen): " + ex.Message); }

               // Baugruppen/Kinder von TopLevelAsm zufügen
               // Kinder nach Browserreihenfoge sortieren
               AlignChildrenWithBrowserOrder(this);
               // geordnete TreeKinder erstellen
               //str.Children.ForEach(child => str.TreeChildren.Add(new TreeChild(str, child)));
               //this.Children.ForEach(child => this.StrukturChildren.Add(new StrukturChild(this, child))); // war aktiv 07.01.
               //foreach (Struktur str in this.Children)
               //{

               //}


               //// Allen Baugruppen StrukturChildren zuweisen (TEST)
               //foreach (Struktur s in allStructs)
               //{
               //   if (s.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)
               //   {
               //      // Kinder nach Browserreihenfoge sortieren
               //      AlignChildrenWithBrowserOrder(s);
               //      // geordnete TreeKinder erstellen
               //      s.Children.ForEach(child => s.StrukturChildren.Add(new StrukturChild(s, child)));
               //   }
               //}

               // StrukturChildren rekursiv erstellen
               //CreateStrukturChildren(this);
               //this.StrukturChildren.ForEach(child => CreateStrukturChildren(child));

               // Selection
               if (Selection.Count > 0)
               {
                  this.Children.Clear();
                  // this.StrukturChildren.Clear();

                  foreach (string selDoc in Selection)
                  {
                     Debug.WriteLine($"this: {this.SourceFileName}; Selection: {selDoc}");
                     Struktur s = null;
                     s = allStructs.Find(f => f.SourceFullFileName == selDoc);
                     if (s != null)
                        this.AddChild(s);
                  }
                  // nach Browserreihenfolge sortieren
                  this.AlignChildrenWithBrowserOrder(this);

                  // KindesKinder der Selection hinzufügen, aber doppelte rausfiltern
                  SelectedChildren.ForEach(sc => { if (!Children.Contains(sc)) Children.Add(sc); });
               }
               // jetzt ist alles erstellt
               // schauen ob schon doppelte Dateien oder mit dem Kopie-Namen existieren
               CheckForKonflikte();
            } // TopLevelAssembly
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler StrukturVonInventor.New: " + ex.Message);
         }
      }

      public Struktur() { }

      //public Struktur(Struktur inputStruktur) // zum Test für StrukturChild
      //{
      //   // evt für StrukturChild für Vererbung

      //   SourceDocument = inputStruktur.SourceDocument;

      //   SourceFullFileName = SourceDocument.FullFileName;
      //   DisplayName = SourceDocument.DisplayName;
      //   InvApp = SourceDocument.Parent;
      //   ProjMgr = InvApp.DesignProjectManager;
      //   DocumentTypEnum = inputStruktur.DocumentTypEnum;

      //   // Status initialisieren
      //   StatusText = string.Empty;

      //   // Zeichnungen suchen
      //   ZeichnungSuchen = inputStruktur.ZeichnungSuchen;
      //   DrawingImageEnum = inputStruktur.DrawingImageEnum;
      //   if (ZeichnungSuchen)
      //   {
      //      DwgPaths = inputStruktur.DwgPaths;
      //      IdwPaths = inputStruktur.IdwPaths;
      //   }

      //   Children = inputStruktur.Children; // Liste im Original behalten
      //   Parents = inputStruktur.Parents;
      //   StrukturChildren = inputStruktur.StrukturChildren;

      //   //Children = inputStruktur.Children.ToList(); // Kopie der Liste erstellen
      //   //Parents = inputStruktur.Parents.ToList();
      //   //StrukturChildren = inputStruktur.StrukturChildren.ToList();

      //}

      #region CopyAndRemap

      internal void Copy3D(bool WriteZusatzProperty, bool WriteUrsprung)
      {
         // kopiert das 3D-Objekt (ipt oder asm)

         if (ErrorOccurred) return;

         try
         {
            // Objekt kopieren
            if (!CopyModelFileAlreadyExists)
            {
               StatusText = "Kopieren der 3D-Datei";
               Status = StatusInfo.WaitStatusEnum;
               OnStatusChanged(new StrukturEventArgs());

               // neuen Pfad anlegen
               System.IO.Directory.CreateDirectory(CopyPath); // evt noch auf Fehler prüfen ob Pfad angelegt werden kann

               // Inventor still machen
               InvApp.SilentOperation = true;

               // 3D Speichern Unter
               // SourceDocument.SaveAs(GetCopyModelFullFileName, True)
               // 3D Kopieren, keine Ahnung was besser ist
               System.IO.File.Copy(SourceFullFileName, GetCopyModelFullFileName(), true); // überschreiben falls vorhanden, evt Fehler abfangen wenn Datei geöffnet bzw nicht gelöscht werden kann

               // DateiSchreibschutz entfernen
               SchreibschutzEntfernen(GetCopyModelFullFileName());
              
               // Document in InfoObject schreiben
               CopyModelDocument = InvApp.Documents.Open(GetCopyModelFullFileName(), DEBUGVISIBLE); // True nur für Debug

               // iProps bereinigen
               clsiProperties props = new clsiProperties(CopyModelDocument, true);
               ClearIProps(props);

               // iProps aktualisieren
               props.PartNumber = System.IO.Path.GetFileNameWithoutExtension(GetCopyModelFullFileName());
               props.CreationTime = DateTime.Now.Date;
               props.Designer = Globals.InventorApplication.UserName;
               props.Author = Globals.InventorApplication.UserName;
               // DisplayName zurücksetzten gibt bei iParts aber einen Fehler
               if (CopyModelDocument.DocumentType == Inventor.DocumentTypeEnum.kPartDocumentObject)
               {
                  PartDocument partDoc = (PartDocument)CopyModelDocument;
                  if (!partDoc.ComponentDefinition.IsiPartMember)
                     CopyModelDocument.DisplayName = "";
               }
               else
                  CopyModelDocument.DisplayName = "";

               if (WriteZusatzProperty)
               {
                  Debug.WriteLine(System.IO.Path.GetFileName(GetCopyModelFullFileName()) + " - ZusatzProp Schreiben");
                  StatusText = System.IO.Path.GetFileName(GetCopyModelFullFileName()) + " - ZusatzProp Schreiben";
                  props.SetUserProperty(ZusatzPropName, ZusatzPropValue, true, false);
               }

               // Zusatzproperties schreiben
               if (Settings.ZusatzProps.Count > 0)
               {
                  foreach (string s in Settings.ZusatzProps)
                  {
                     ZusatzProp zp = GetZusatzProp(s);
                     if (zp != null && zp.Modified)
                     {
                        Debug.WriteLine($"{System.IO.Path.GetFileName(GetCopyModelFullFileName())} - ZusatzProp Schreiben: {s} -> {zp.Wert}");
                        StatusText = $"{System.IO.Path.GetFileName(GetCopyModelFullFileName())} - ZusatzProp Schreiben: {s} -> {zp.Wert}";
                        Property prop = null;
                        props.GetProperty(s, ref prop);
                        if (prop != null)
                           prop.Value = zp.Wert;
                     }
                  }
               }

               if (WriteUrsprung)
               {
                  Debug.WriteLine(System.IO.Path.GetFileName(GetCopyModelFullFileName()) + " - UrsprungProp Schreiben");
                  StatusText = System.IO.Path.GetFileName(GetCopyModelFullFileName()) + " - UrsprungProp Schreiben";
                  props.SetUserProperty(mUrsprungPropName, SourceFullFileName, true);
               }

               // jetzt noch speichern, könnte man auch weglassen -> speichern, sonst gibts kein Vorschaubild
               if (DOCSAVE) CopyModelDocument.Save();

               StatusText = "3D-Datei kopiert";
               Status = StatusInfo.WaitStatusEnum;
               OnStatusChanged(new StrukturEventArgs());
            }
            else
               if (KopieWiederverwenden)
            {
               StatusText = "Existierende 3D-Datei öffnen";
               Status = StatusInfo.WaitStatusEnum;
               OnStatusChanged(new StrukturEventArgs());

               // Inventor still machen
               InvApp.SilentOperation = true;

               // Existierendes Document in InfoObject schreiben
               CopyModelDocument = InvApp.Documents.Open(GetCopyModelFullFileName(), DEBUGVISIBLE); // True nur für Debug
            }
         }

         catch (UnauthorizedAccessException ex)
         {
            Debug.WriteLine("Fehler Struktur.Copy3D: " + ex.Message);
            ErrorOccurred = true;
            StatusText = "Fehler beim Kopieren der 3D-Datei (UnauthorizedAccessException)";
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }

         catch (FileNotFoundException ex)
         {
            Debug.WriteLine("Fehler Struktur.Copy3D: " + ex.Message);
            ErrorOccurred = true;
            StatusText = "Fehler beim Kopieren der 3D-Datei (FileNotFound)";
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }

         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.Copy3D: " + ex.Message);
            // Fehler in InfoObject schreiben
            ErrorOccurred = true;
            StatusText = "Fehler beim Kopieren der 3D-Datei (allgemein)";
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
         finally
         {
            InvApp.SilentOperation = false;
         }
      }

      internal void Remap3D(bool skipDrawing)
      {
         if (ErrorOccurred)
            return;

         try
         {
            foreach (string newParent in mNewParents)
            {
               try
               {
                  StatusText = $"Neue Elterndatei öffnen [{System.IO.Path.GetFileName(newParent)}]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  InvApp.SilentOperation = true; // false;

                  Document parentDoc = InvApp.Documents.Open(newParent, DEBUGVISIBLE); // True nur für DEBUG

                  StatusText = $"3D-Datei [{System.IO.Path.GetFileName(GetCopyModelFullFileName())}] neu verknüpfen mit [{parentDoc.DisplayName}]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  Inventor.File File = parentDoc.File;  // passt denn das hier weil ja die Kopie von Parent aktualisiert werden soll ????

                  FileDescriptor fileDescriptor = null;
                  foreach (FileDescriptor fd in File.ReferencedFileDescriptors)
                  {
                     if (fd.ReferencedFileType == FileTypeEnum.kAssemblyFileType ||
                         fd.ReferencedFileType == FileTypeEnum.kPartFileType)
                     {
                        // bei mehreren Referenzen bei der richtigen aussteigen
                        if (fd.FullFileName.ToLower() == SourceFullFileName.ToLower())
                        {
                           fileDescriptor = fd;
                           break;
                        }
                     }
                  }

                  if (fileDescriptor != null)
                  {
                     fileDescriptor.ReplaceReference(GetCopyModelFullFileName());

                     StatusText = parentDoc.DisplayName + " neu verknüpft";
                     Status = StatusInfo.WaitStatusEnum;
                     OnStatusChanged(new StrukturEventArgs());

                     // parentDoc speichern
                     if (DOCSAVE) parentDoc.Save();
                     StatusText = parentDoc.DisplayName + " gespeichert";
                     Status = StatusInfo.WaitStatusEnum;
                     OnStatusChanged(new StrukturEventArgs());

                     if (!(HasDWG || HasIDW))
                     {
                        // Keine Zeichnung -> wir sind durch
                        StatusText = "Erfolgreich";
                        Status = StatusInfo.OKStatusEnum;
                        OnStatusChanged(new StrukturEventArgs());
                     }
                  }
                  else // Struktur wurde in ElternDatei nicht gefunden -> da muss ein Fehler passiert sein (wg. Separieren)
                  {
                     ErrorOccurred = true;
                     StatusText = "Fehler beim Ersetzen der 3D-Datei in [" + System.IO.Path.GetFileName(newParent) + "]. Datei in Eltern nicht enthalten";
                     Status = StatusInfo.ErrorStatusEnum;
                     OnStatusChanged(new StrukturEventArgs());
                  }
               }
               catch //(Exception ex)
               {
                  ErrorOccurred = true;
                  StatusText = "Fehler beim Ersetzen der 3D-Datei in [" + System.IO.Path.GetFileName(newParent) + "]";
                  Status = StatusInfo.ErrorStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());
               }
            }

            // wenn es die oberste BG ist und keine Zeichnung existiert sind wir jetzt fertig
            // theoretisch sind wir erst fertig, wenn die Kinder der BG erst neu referenziert sind, aber da müsste man aber SetNewParent den Kindern die Struktur der Eltern übergeben, 
            // dass die Kinder dann Fehler in die Elternstruktur schreiben und erst ganz am Schluss überprüfen, ob ein Fehler passiert ist.
            if (((Parents == null) && !(HasDWG || HasIDW)) || skipDrawing)
            {
               // Keine Zeichnung -> wir sind durch
               StatusText = "Erfolgreich";
               Status = StatusInfo.OKStatusEnum;
               OnStatusChanged(new StrukturEventArgs());

               // jetzt noch die Datei schließen bringt hier noch nix
               //try
               //{
               //   Debug.WriteLine("Close CopyModelDocument: " + System.IO.Path.GetFileName(GetCopyModelFullFileName()));
               //   CopyModelDocument.Close();
               //}
               //catch (Exception ex)
               //{
               //   Debug.WriteLine("Fehler Struktur.Remap3D.Close CopyModelDocument: " + ex.Message);
               //}
            }

         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.Remap3D: " + ex.Message);
            // Fehler in InfoObject schreiben
            ErrorOccurred = true;
            StatusText = "Fehler beim Ersetzen der 3D-Datei";
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
         finally
         {
            InvApp.SilentOperation = false;
         }
      }

      internal void CopyDWG(bool WriteUrsprung)
      {
         // evt. Zeichnung öffnen und mit Speichern Unter kopieren

         if (ErrorOccurred)
            return;

         // bei KopieWiederverwenden Zeichnung überspringen
         if (KopieWiederverwenden)
         {
            StatusText = "Erfolgreich";
            Status = StatusInfo.OKStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
            return;
         }

         try
         {
            // IDW kopieren
            if (HasIDW)
            {
               if (System.IO.File.Exists(GetSourceIDWFullFileName()))
               {
                  // send status
                  StatusText = $"Erstelle idw-Datei: [{CopyBaseFileName}.idw]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  // If Not IO.File.Exists(newIdwFullName) Then
                  // copy idw file
                  System.IO.File.Copy(GetSourceIDWFullFileName(), GetCopyIDWFullFileName(), true); // überschreiben falls vorhanden, evt Fehler abfangen wenn Datei geöffnet bzw nicht gelöscht werden kann
                                                                                                   // remap idw file
                                                                                                   // InfoObject.CopyFullFileName = newIdwFullName

                  // DateiSchreibschutz entfernen
                  SchreibschutzEntfernen(GetCopyIDWFullFileName());
                 
                  RemapDWG(GetCopyIDWFullFileName(), GetSourceIDWFullFileName(), WriteUrsprung, true);
               }
            }

            // DWG kopieren
            if (HasDWG)
            {
               if (System.IO.File.Exists(GetSourceDWGFullFileName()))
               {
                  // send status
                  StatusText = $"Erstelle dwg-Datei: [{CopyBaseFileName}.dwg]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  // If Not IO.File.Exists(newDwgFullName) Then
                  // copy dwg file
                  System.IO.File.Copy(GetSourceDWGFullFileName(), GetCopyDWGFullFileName(), true); // überschreiben falls vorhanden
                                                                                                   // remap dwg file
                                                                                                   // InfoObject.CopyFullFileName = newDwgFullName

                  // DateiSchreibschutz entfernen
                  SchreibschutzEntfernen(GetCopyDWGFullFileName());
                 
                  RemapDWG(GetCopyDWGFullFileName(), GetSourceDWGFullFileName(), WriteUrsprung, true);
               }
            }
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CopyDWG" + Constants.vbCrLf + ex.Message);
            // send status
            StatusText = "Fehler beim Kopieren der Zeichnungsdatei.";
            ErrorOccurred = true;
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
      }

      internal void CopyDWGs(bool WriteUrsprung, bool useRelativePath)
      {
         // nur wenn ZeichnungSuchen

         if (ErrorOccurred)
            return;

         // bei KopieWiederverwenden Zeichnung überspringen
         if (KopieWiederverwenden)
         {
            StatusText = "Erfolgreich";
            Status = StatusInfo.OKStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
            return;
         }

         try
         {
            int i = DwgPaths.Length + IdwPaths.Length; // zum Zählen wenn die letzte Zeichnung weggeschickt wurde
            // DWGs
            foreach (string sourceFile in DwgPaths)
            {
               if (System.IO.File.Exists(sourceFile))
               {
                  string newDrawingName = GetNewDrawingName(sourceFile, useRelativePath);
                  // send status
                  StatusText = $"Erstelle dwg-Datei: [{System.IO.Path.GetFileName(newDrawingName)}]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  // neuen Pfad anlegen  // PASST NOCH NICHT
                  System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(newDrawingName));

                  System.IO.File.Copy(sourceFile, newDrawingName, true);

                  // DateiSchreibschutz entfernen
                  SchreibschutzEntfernen(newDrawingName);
                  
                  i -= 1;

                  RemapDWG(newDrawingName, sourceFile, WriteUrsprung, i > 0 ? false : true);
               }
            }
            // IDWs
            foreach (string sourceFile in IdwPaths)
            {
               if (System.IO.File.Exists(sourceFile))
               {
                  string newDrawingName = GetNewDrawingName(sourceFile, useRelativePath);
                  // send status
                  StatusText = $"Erstelle idw-Datei: [{System.IO.Path.GetFileName(newDrawingName)}]";
                  Status = StatusInfo.WaitStatusEnum;
                  OnStatusChanged(new StrukturEventArgs());

                  // neuen Pfad anlegen
                  System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(newDrawingName));

                  System.IO.File.Copy(sourceFile, newDrawingName, true);

                  // DateiSchreibschutz entfernen
                  SchreibschutzEntfernen(newDrawingName);
                
                  i -= 1;

                  RemapDWG(newDrawingName, sourceFile, WriteUrsprung, i > 0 ? false : true);
               }
            }
         }
         catch (DirectoryNotFoundException ex)
         {
            Debug.WriteLine("Fehler Struktur.CopyDWGs" + Constants.vbCrLf + ex.Message);
            // send status
            StatusText = "Fehler beim Kopieren der Zeichnungs-Datei (DirectoryNotFoundException).";
            ErrorOccurred = true;
            //Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CopyDWGs" + Constants.vbCrLf + ex.Message);
            // send status
            StatusText = "Fehler beim Kopieren der Zeichnungs-Datei (allgemein).";
            ErrorOccurred = true;
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
      }

      private void RemapDWG(string newDrawingName, string sourceDrawingName, bool writeUrsprung, bool isFinalDrawing)
      {
         // für DWG und IDW

         // abort if previous error occurred
         if (ErrorOccurred)
            return;

         Inventor.DrawingDocument drawDocument = null;

         // check if copyModelFile exists
         if (!CopyModelFileAlreadyExists)
         {
            // send status
            StatusText = $"Die erwartete 3D-Datei {System.IO.Path.GetFileName(GetCopyModelFullFileName())} ist nicht vorhanden"; // "Expected model file " & IO.Path.GetFileName(infoObject.copyModelFullFileName) & " doesn't exist"
            ErrorOccurred = true;
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
            return;
         }

         try
         {
            if (System.IO.File.Exists(newDrawingName))
            {
               // send status
               StatusText = $"Öffne Zeichnung: {System.IO.Path.GetFileName(newDrawingName)}"; // "Open drawing file: " & IO.Path.GetFileName(newDwgName)
               Status = StatusInfo.WaitStatusEnum;
               OnStatusChanged(new StrukturEventArgs());

               // Dim remapTransaction As Inventor.Transaction = transactionManager.StartTransactionForDocumentOpen("RemapTransaction")
               drawDocument = (DrawingDocument)InvApp.Documents.Open(newDrawingName, DEBUGVISIBLE); // true nur beim Debuggen

               // start a new transaction for a new file
               // Dim transactionManager As Inventor.TransactionManager = InventorApplication.TransactionManager
               // Dim remapTransaction As Inventor.Transaction = transactionManager.StartTransaction(drawDocument, "RemapDWGTransaction")

               List<string> ReferencedDocs = new List<string>();

               foreach (Sheet sheet in drawDocument.Sheets)
               {
                  foreach (DrawingView dwgView in sheet.DrawingViews)
                  {
                     string referencedFileName = dwgView.ReferencedFile.FullFileName;
                     if (!ReferencedDocs.Contains(referencedFileName))
                        ReferencedDocs.Add(referencedFileName);
                  }
               }

               switch (ReferencedDocs.Count)
               {
                  case 0: // The drawing has no referenced model file
                     {

                        // change the status info but don't send yet
                        StatusText = "Die Zeichnung bezieht sich auf kein 3D-Modell"; // "The drawing has no referenced model file."
                        ErrorOccurred = true;
                        Status = StatusInfo.ErrorStatusEnum;
                        break;
                     }

                  case object _ when ReferencedDocs.Count > 0:   // 1
                     {
                        // send status
                        StatusText = $"Zeichnungsreferenz neu zuweisen [{System.IO.Path.GetFileName(newDrawingName)}]"; // "Remapping drawing reference."
                        Status = StatusInfo.WaitStatusEnum;
                        OnStatusChanged(new StrukturEventArgs());
                        Inventor.File File = drawDocument.File;

                        foreach (FileDescriptor fd in File.ReferencedFileDescriptors)
                        {
                           if (fd.ReferencedFileType == FileTypeEnum.kAssemblyFileType ||
                               fd.ReferencedFileType == FileTypeEnum.kPartFileType)       // do können JPGs dabei sein, könnte man auch mit kForeignFiletype oder so ähnich rausfiltern
                           {
                              // Liste durchgehen und schauen, welche Dateien alles neue Referenzen bekommen
                              Struktur match = null;
                              match = AllStruktsFromTopLevel.Find(s => s.WirdNeueDatei && fd.FullFileName == s.SourceFullFileName);

                              if (match != null)
                              {
                                 Debug.WriteLine($"Zeichnungsreferenz ersetzen für: {fd.FullFileName}");

                                 // send status
                                 StatusText = $"Zeichnungsreferenz [{System.IO.Path.GetFileName(fd.FullFileName)}] ersetzen durch [{System.IO.Path.GetFileName(match.GetCopyModelFullFileName())}]"; // "Remapping drawing reference."
                                 Status = StatusInfo.WaitStatusEnum;
                                 OnStatusChanged(new StrukturEventArgs());

                                 fd.ReplaceReference(match.GetCopyModelFullFileName());
                              }
                           }

                           // change the status
                           if (isFinalDrawing)
                           {
                              StatusText = "Erfolgreich"; // "Successful"
                              Status = StatusInfo.OKStatusEnum;
                           }
                        }
                        break;
                     }
                     //{
                     //   // MsgBox("one drawing view")
                     //   // send status
                     //   StatusText = $"Zeichnungsreferenz neu zuweisen [{System.IO.Path.GetFileName(newDrawingName)}]"; // "Remapping drawing reference."
                     //   Status = StatusInfo.WaitStatusEnum;
                     //   OnStatusChanged(new StrukturEventArgs());
                     //   Inventor.File File = drawDocument.File;
                     //   // Hier war eine Textur ...JPG referenziert und verursacht einen Fehler
                     //   FileDescriptor fileDescriptor = null;
                     //   foreach (FileDescriptor fd in File.ReferencedFileDescriptors)
                     //   {
                     //      if (fd.ReferencedFileType == FileTypeEnum.kAssemblyFileType ||
                     //          fd.ReferencedFileType == FileTypeEnum.kPartFileType)
                     //      {
                     //         // bei mehreren Referenzen bei der richtigen aussteigen
                     //         if (fd.FullFileName.ToLower() == SourceFullFileName.ToLower())
                     //         {
                     //            fileDescriptor = fd;
                     //            break;
                     //         }
                     //      }
                     //   }
                     //   // fileDescriptor = File.ReferencedFileDescriptors.Item(1)
                     //   if (fileDescriptor != null)
                     //   {
                     //      fileDescriptor.ReplaceReference(GetCopyModelFullFileName());

                     //      // change the status
                     //      if (isFinalDrawing)
                     //      {
                     //         StatusText = "Erfolgreich"; // "Successful"
                     //         Status = StatusInfo.OKStatusEnum;
                     //         //StatusChanged?.Invoke(this);
                     //      }
                     //   }
                     //   else
                     //   {
                     //      // change the status info
                     //      StatusText = "Die referenzierte Datei ist nicht vorhanden"; // "Referenced file missing."
                     //      Status = StatusInfo.FileMissingEnum;
                     //      OnStatusChanged(new StrukturEventArgs());
                     //   }
                     //   break;
                     //}
               }

               // set correct partnumber to avoid message from SaveHelper
               clsiProperties props = new clsiProperties(drawDocument, true);
               props.PartNumber = System.IO.Path.GetFileNameWithoutExtension(newDrawingName);
               props.CreationTime = DateTime.Now.Date;
               props.Author = InvApp.UserName;
               props.Designer = InvApp.UserName;

               // iProps bereinigen
               ClearIProps(props);

               if (writeUrsprung)
                  props.SetUserProperty(mUrsprungPropName, sourceDrawingName);

               // suppress saving dialog
               InvApp.SilentOperation = true;
               if (DOCSAVE) drawDocument.Save();
               drawDocument.Close();
               drawDocument = null;
               InvApp.SilentOperation = false;

               // send status
               OnStatusChanged(new StrukturEventArgs());
            }
            else
            {
               // MsgBox("Error during remapping. Check if new drawing exists")
               // send status
               StatusText = "Fehler beim Zuweisen der Zeichnung. Überprüfen Sie ob die Datei existiert"; // "Error during remapping. Check if new drawing exists."
               ErrorOccurred = true;
               Status = StatusInfo.ErrorStatusEnum;
               OnStatusChanged(new StrukturEventArgs());
            }
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.RemapDWG " + ex.Message);
            // send status
            StatusText = "Fehler beim Zuweisen der Zeichnung"; // "Error during remapping DWG."
            ErrorOccurred = true;
            Status = StatusInfo.ErrorStatusEnum;
            OnStatusChanged(new StrukturEventArgs());
         }
         finally
         {
            if (drawDocument != null)
            {
               if (DOCSAVE) drawDocument.Save();
               drawDocument.Close();
            }
            InvApp.SilentOperation = false;
         }
      }

      private string GetNewDrawingName(string sourceDrawingName, bool useRelativePath)
      {
         //string pfad = System.IO.Path.GetDirectoryName(sourceDrawingName);
         string ext = System.IO.Path.GetExtension(sourceDrawingName);
         string sourceFileName = System.IO.Path.GetFileNameWithoutExtension(sourceDrawingName);

         string copyFileName = sourceFileName.Replace(SourceFileNameWithoutExt, CopyBaseFileName);

         if (useRelativePath)
         {
            string relPathCadToDrawing = frmBGKopierenC.GetRelativePath(System.IO.Path.GetDirectoryName(SourceFullFileName), System.IO.Path.GetDirectoryName(sourceDrawingName));
            return System.IO.Path.Combine(CopyPath, relPathCadToDrawing, copyFileName) + ext;
         }
         else
            return System.IO.Path.Combine(CopyPath, copyFileName) + ext;
      }

      internal bool ClearIProps(clsiProperties iProps)
      {
         // löscht die Werte der angegeben iProperties beim Kopieren
         // wenn kein Wert angegeben ist, dann wird auch nichts gelöscht
         bool result = false;
         try
         {
            List<string> clearProps = new List<string>();
            try
            {
               string temp = null;
               temp = Globals.iniMgr.GetValue("KOPIEREN", "iPropsBereinigen");
               if (!string.IsNullOrEmpty(temp))
               {
                  string[] tempStr = temp.Split('|');
                  foreach (string str in tempStr)
                     clearProps.Add(str.ToLower());
               }
               temp = null;
            }
            catch (Exception ex)
            {
               Debug.WriteLine("Fehler beim Lesen der Einstellungen (ini): " + ex.Message);
            }

            // einzelne iProps Wert löschen
            Property prop = null;
            foreach (string clearProp in clearProps)
            {
               clsiProperties.PropertyTypeEnum res = clsiProperties.PropertyTypeEnum.None;
               res = iProps.GetProperty(clearProp, ref prop);
               if (res == clsiProperties.PropertyTypeEnum.InventorProp || res == clsiProperties.PropertyTypeEnum.UserProp)
               {
                  if (prop != null)
                  {
                     prop.Value = string.Empty;
                     prop.Expression = string.Empty;
                  }
               }
            }

            // BenutzerProps löschen
            if (clearProps.Contains("*benutzer*"))
               iProps.DeleteAllUserProperties();

            // InventorProps rücksetzen
            if (clearProps.Contains("*inventor*"))
               iProps.CleanAllInventorProperties();

            result = true;
         }
         catch (Exception ex) { Debug.WriteLine("Fehler Kopieren CleariProps: " + ex.Message); }

         return result;
      }

      private bool SchreibschutzEntfernen(string fileName)
      {
         // entfernt den Windows-Schreibschutz 
         bool result = false;
         try
         {
            if (System.IO.File.Exists(fileName))
            {
               FileAttributes a = System.IO.File.GetAttributes(fileName);
               a &= ~FileAttributes.ReadOnly;
               System.IO.File.SetAttributes(fileName, a);

               result = true;
            }
         }
         catch (Exception ex) { Debug.WriteLine("Fehler Kopieren SchreibschutzEntfernen: " + ex.Message); }

         return result;
      }

      #endregion

      #region Methoden

      internal void SetUrsprungPropName(string ursprungPropName)
      {
         mUrsprungPropName = ursprungPropName;
      }

      internal void AddChild(Struktur child)
      {
         Children.Add(child);
      }

      internal void AddParent(Struktur parent)
      {
         if (!Parents.Contains(parent)) Parents.Add(parent);
      }

      internal void RemoveParent(Struktur parent)
      {
         Parents.Remove(parent);
      }

      internal void SetNewFileName(string newName)
      {
         CopyBaseFileName = newName;
         CheckForKonflikte();
      }

      internal virtual void SetNewParent(bool onlyCopy)
      {
         // merkt sich das neue ElternTeil wenn Struktur kopiert wird
         // wird aber seit StukturProxy nicht mehr erreicht und daher im Proxy behandelt
         if (Parents != null)
            foreach (Struktur pStr in Parents)
            {
               if (pStr.Checked)
                  mNewParents.Add(pStr.GetCopyModelFullFileName()); // wenn Eltern kopiert wird, dann KopieName merken
               else
                  mNewParents.Add(pStr.SourceFullFileName); // sonst Eltern direkt merken
            }
      }

      internal Struktur GetStrukturOfDocument(Document InputDoc)
      {
         Struktur result = null;
         result = AllStruktsFromTopLevel.Find(x => x.SourceFullFileName == InputDoc.FullFileName);
         return result;
      }

      internal Struktur Clone(Struktur newParent)
      {
         // zum Erstellen eines Duplikats einer bestehenden Struktur
         Struktur cloneStr = new Struktur(this.SourceDocument, false);

         if (ZeichnungSuchen)
         {
            cloneStr.ZeichnungSuchen = true;
            cloneStr.DwgPaths = DwgPaths;
            cloneStr.IdwPaths = IdwPaths;
         }

         // Pfade mitnehmen
         cloneStr.CopyBasePath = CopyBasePath;
         cloneStr.SubPfadVonIni = SubPfadVonIni;
         cloneStr.SubPfadVonListe = SubPfadVonListe;  // brauchts des?
         cloneStr.CopyBaseFileName = CopyBaseFileName;  // brauchts des??
         cloneStr.CheckState = CheckState;

         ////cloneStr.mInvApp = mInvApp;
         ////cloneStr.mProjMgr = mProjMgr;
         ////cloneStr.StatusText = string.Empty;
         //cloneStr.InvApp = Globals.InventorApplication;
         //cloneStr.ProjMgr = InvApp.DesignProjectManager;

         // Kinder und Eltern mitnehmen
         Children.ForEach(c => cloneStr.AddChild(c)); // Kopie der KinderListe erstellen  cloneStr.Children = new List<Struktur>(Children);
         StrukturChildren.ForEach(sc => cloneStr.StrukturChildren.Add(sc)); // Kopie der StrukturKinderListe erstellen
                                                                            // Parents.ForEach(p => cloneStr.AddParent(p)); // Kopie der ParentListe erstellen
         cloneStr.AddParent(newParent);  // Testen obs passt -> sollte passen

         return cloneStr;
      }

      internal virtual void ClearStatus()
      {
         mStatusCollection.Clear();
         Status = StatusInfo.EmptyStatusEnum;
         StatusText = "";
      }

      internal void CheckForKonflikte()
      {
         // hier nur auf eine Struktur(TopStruktur) anwenden weil dann gleichzeitig alle geprüft werden 

         CheckForInvalidCharacters();

         CheckForDuplicateBaseFileName();

         CheckForIPartKonflikt();

         CheckForDuplicateCopyFileNameMitAuswertung();

         Debug.WriteLine("CheckForDupliactes beendet.");
      }

      private void CheckForInvalidCharacters()
      {
         // sucht nach ungültigen Zeichen im neuen Dateinamen
         try
         {
            foreach (Struktur str in AllStruktsFromTopLevel)
            {
               if (str.Checked)
               {
                  bool hasBadChar = false;
                  foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                  {
                     if (str.CopyBaseFileName.Contains(c))
                        hasBadChar = true;
                  }
                  str.CopyBaseNameHasBadChars = hasBadChar;
                  hasBadChar = false;
               }
            }
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CheckForInvalidCharacters: " + ex.Message);
         }
      }

      private void CheckForDuplicateCopyFileNameMitAuswertung()
      {
         // wertet die Suche nach Doppelten und InvalidCharakters aus und setzt den Status
         try
         {
            foreach (Struktur str in AllStruktsFromTopLevel)
            {
               Debug.WriteLine("CheckForDuplicateCopyFileName " + str.SourceFileName);

               if (str.CheckState == CheckState.Checked)
               {
                  string statusMsg = "Datei existiert bereits: ";
                  bool fileExists = false;

                  // 3D Modell
                  if (str.CopyModelFileAlreadyExists)
                  {
                     statusMsg += " " + str.SourceExtension.Replace(".", "");
                     fileExists = true;
                  }

                  // DWG
                  if (str.CopyDWGFileAlreadyExists)
                  {
                     statusMsg += " dwg";
                     fileExists = true;
                  }

                  // DWG
                  if (str.CopyIDWFileAlreadyExists)
                  {
                     statusMsg += " idw";
                     fileExists = true;
                  }

                  // Auswertung
                  if (str.CopyBaseNameHasBadChars)
                  {
                     str.Status = StatusInfo.AchtungEnum;
                     str.StatusText = "neuer Name enth. ungültige Zeichen";
                  }
                  else if (str.CopyBaseNameAlreadyExists)
                  {
                     str.Status = StatusInfo.AchtungEnum;
                     str.StatusText = "neuer Name bereits vergeben";
                  }
                  else if (fileExists && !str.KopieWiederverwenden)
                  {
                     str.Status = StatusInfo.AchtungEnum;
                     str.StatusText = statusMsg;
                  }
                  else if (str.IPartKonflikt)
                  {
                     str.Status = StatusInfo.AchtungEnum;
                     str.StatusText = "Auswahl der zugehörigen iPart-Mutter überprüfen";
                  }
                  else
                  {
                     str.Status = StatusInfo.EmptyStatusEnum;
                     str.StatusText = string.Empty;
                  }
               }
               else  // Elemente ohne Haken Status zurücksetzen
               {
                  str.Status = StatusInfo.EmptyStatusEnum;
                  str.StatusText = string.Empty;
               }
            }
         }
         catch (Exception ex) { Debug.WriteLine("Fehler Struktur.CheckForDuplicateCopyFileName: " + ex.Message); }
      }

      private void CheckForDuplicateBaseFileName()
      {
         // schaut ob der neue Dateiname nicht schon sonst irgendwo in einem Element vorkommt
         // Debug.WriteLine("CheckForDuplicateBaseFileName " & AllStruktsFromTopLevel.Count.ToString)

         try
         {
            // https://linqsamples.com/linq-to-objects/conversion/ToDictionary
            // nur angehakte untersuchen und nach GetIntendedCopyBaseFileName Gruppieren weil seit Separieren ich immer einen Wert für den vorgesehenen neuen Namen brauche
            //Dictionary<string, IEnumerable<Struktur>> doppelte = AllStruktsFromTopLevel.FindAll(s => s.CheckState == CheckState.Checked).GroupBy(s => s.CopyBaseFileName).Where(g => g.Count() > 1).ToDictionary(x => x.Key, y => y.AsEnumerable());
            //Dictionary<string, IEnumerable<Struktur>> einfache = AllStruktsFromTopLevel.FindAll(s => s.CheckState == CheckState.Checked).GroupBy(s => s.CopyBaseFileName).Where(g => g.Count() == 1).ToDictionary(x => x.Key, y => y.AsEnumerable());
            Dictionary<string, IEnumerable<Struktur>> doppelte = AllStruktsFromTopLevel.FindAll(s => s.CheckState == CheckState.Checked).GroupBy(s => s.GetIntendedCopyBaseFileName()).Where(g => g.Count() > 1).ToDictionary(x => x.Key, y => y.AsEnumerable());
            Dictionary<string, IEnumerable<Struktur>> einfache = AllStruktsFromTopLevel.FindAll(s => s.CheckState == CheckState.Checked).GroupBy(s => s.GetIntendedCopyBaseFileName()).Where(g => g.Count() == 1).ToDictionary(x => x.Key, y => y.AsEnumerable());


            // doppelte: Status von Struktur setzen
            foreach (var dic in doppelte)
            {
               foreach (Struktur str in dic.Value)
               {
                  // Debug.WriteLine(" str: " & str.SourceFileName)
                  // str.Status = StatusInfo.NewNameDuplicateEnum
                  // str.StatusText = "neuer Name bereits vergeben"
                  //if (!string.IsNullOrEmpty(str.CopyBaseFileName))  // war bei GroupBy(s => s.CopyBaseFileName) noch aktiv; jetzt wird aber nach IntendedCopyBaseFileName gesucht,  der hat immer einen Wert
                  str.CopyBaseNameAlreadyExists = true;
               }
            }

            // einmalige: Status von Struktur zurücksetzen
            foreach (var dic in einfache)
            {
               foreach (Struktur str in dic.Value)
                  // Debug.WriteLine(" str: " & str.SourceFileName)
                  // str.Status = StatusInfo.EmptyStatusEnum
                  // str.StatusText = String.Empty
                  str.CopyBaseNameAlreadyExists = false;
            }
         }
         // https://stackoverflow.com/questions/26874187/group-by-and-count-with-linq-vb-net
         // groups = From strukt In mAllStructs Group strukt By strukt.CopyBaseFileName Into Group Where Group.Count > 1 Select strukt
         // https://stackoverflow.com/questions/14660240/linq-group-by-with-multiple-parameters
         // Beispiele LINQ
         // https://www.tutlane.com/tutorial/linq/linq-groupby-method

         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CheckForDuplicateCopyFileName: " + ex.Message);
         }
      }

      private void CheckForIPartKonflikt()
      {
         try
         {
            List<Struktur> problemParts = AllStruktsFromTopLevel.FindAll(s => s.DocumentTypEnum == DocumentTypeEnum.kiPart && s.Checked).Where(s => s.Children.Any(c => !c.Checked)).ToList();
            List<Struktur> guteParts = AllStruktsFromTopLevel.FindAll(s => s.DocumentTypEnum == DocumentTypeEnum.kiPart && s.Checked).Where(s => s.Children.All(c => c.Checked)).ToList();
            problemParts.ForEach(x => x.IPartKonflikt = true);
            guteParts.ForEach(x => x.IPartKonflikt = false);
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CheckForIPartKonflikt: " + ex.Message);
         }
      }

      private DocumentTypeEnum GetDocTypeEnum(object InputObject)
      {
         // Typen: http://forums.autodesk.com/t5/inventor-customization/what-s-the-type-of-a-documentsubtype-vb-net/m-p/5614474/highlight/true#M55629

         DocumentTypeEnum result = DocumentTypeEnum.kNone;
         switch (true)
         {
            case object _ when InputObject is Document:
               {
                  Document document = (Document)InputObject;
                  switch (document.SubType)
                  {
                     case "{4D29B490-49B2-11D0-93C3-7E0706000000}":
                        {
                           result = DocumentTypeEnum.kBauteil;
                           PartDocument partDoc = (PartDocument)document;
                           PartComponentDefinition partDocDefinition = partDoc.ComponentDefinition;
                           if (partDocDefinition.IsContentMember)
                              result = DocumentTypeEnum.kCCTeil;
                           if (partDocDefinition.IsiPartMember)
                              result = DocumentTypeEnum.kiPart;
                           if (partDocDefinition.IsiPartFactory)
                              result = DocumentTypeEnum.kiPartFactory;
                           break;
                        }

                     case "{9C464203-9BAE-11D3-8BAD-0060B0CE6BB4}":
                        {
                           result = DocumentTypeEnum.kBlech;
                           break;
                        }

                     case "{E60F81E1-49B3-11D0-93C3-7E0706000000}":
                        {
                           result = DocumentTypeEnum.kBaugruppe;
                           break;
                        }

                     case "{28EC8354-9024-440F-A8A2-0E0E55D635B0}":
                        {
                           result = DocumentTypeEnum.kSchweissBaugruppe;
                           break;
                        }

                     default:
                        {
                           result = DocumentTypeEnum.kNone;
                           break;
                        }
                  }
                  break;
               }
         }

         // Bibliotheksteil schauen, aber CCTeil überspringen weil die automatisch alle in einer Bib wären
         if (!(result == DocumentTypeEnum.kCCTeil))
         {
            LocationTypeEnum pathType = LocationTypeEnum.kUnknownLocation;
            string pathName = "";
            ProjMgr.IsFileInActiveProject(SourceFullFileName, out pathType, out pathName);
            if (pathType == LocationTypeEnum.kLibraryLocation)
               result = DocumentTypeEnum.kBibliothek;
         }

         // Kaufteile, Phantom merken
         if (InputObject is PartDocument prtDoc)
            if (prtDoc.ComponentDefinition.BOMStructure == BOMStructureEnum.kPurchasedBOMStructure)
               IsKaufTeil = true;
            else if (prtDoc.ComponentDefinition.BOMStructure == BOMStructureEnum.kPhantomBOMStructure)
               IsPhantomTeil = true;

         if (InputObject is AssemblyDocument asmDoc)
            if (asmDoc.ComponentDefinition.BOMStructure == BOMStructureEnum.kPurchasedBOMStructure)
               IsKaufTeil = true;
            else if (asmDoc.ComponentDefinition.BOMStructure == BOMStructureEnum.kPhantomBOMStructure)
               IsPhantomTeil = true;

         return result;
      }

      private void CollectAllChildren(ref List<Struktur> children, Struktur childStrukt)  // hier noch StrukturChildren sammeln
      {
         // hat gut funktioniert vor alles als StukturChild. Muss auch alle StrukturChilren finden wegen Separieren
         foreach (StrukturProxy sc in childStrukt.StrukturChildren)
         {
            //Struktur str = sc.ChildStruktur;
            if (!children.Contains(sc)) children.Add(sc);

            //if (sc.BasisStruktur.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)  // stopt bei abgeleiteten Baugruppen
            if (sc.BasisStruktur.HasChildren)
               CollectAllChildren(ref children, sc);

         }


         //if (childStrukt is StrukturChild)
         //{
         //foreach (StrukturChild sc in childStrukt.StrukturChildren)  // da passt was noch nicht weil die Liste nicht vollständig gefüllt wird
         //{
         //   Struktur str = sc.ChildStruktur;
         //   if (!Children.Contains(str)) Children.Add(sc);

         //   if (str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)
         //      CollectAllChildren(ref children, str);
         //}
         //}
         //else

         //foreach (Struktur str in childStrukt.Children)
         //{
         //   // If Not Children.Contains(struct, New StrukturComparer) Then Children.Add(struct)
         //   if (!children.Contains(str))
         //      children.Add(str);

         //   if (str.SourceDocument.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)
         //      CollectAllChildren(ref children, str);
         //}
      }

      internal Struktur GetTopLevelStructure()
      {
         Struktur result = null;
         try
         {
            if (Parents == null)
               result = this;
            else
            {
               Struktur parent = this.Parents[0];
               while (!(parent.Parents == null))
                  parent = parent.Parents[0];
               result = parent;
            }
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.GetTopLevelStructure: " + ex.Message);
         }
         return result;
      }

      bool IEquatable<Struktur>.Equals(Struktur other)
      {
         // brauchts für Compare
         // aber aufpassen wenn Separieren, dann gibt's 2 Elemente mit dem selben SourcefullFileName -> daher nochmal separate Unterscheidung notwendig; kann evt. weitere Probleme machen
         // wenn mehrere Separiert werden. Daher Unterscheidung durch ID
         //if ((this.SourceFullFileName.ToLowerInvariant() == other.SourceFullFileName.ToLowerInvariant()) && this.Separieren == other.Separieren)
         if (this.ID == other.ID)//(this.ID.Equals(other.ID))
            return true;
         else
            return false;
      }

      private void AlignChildrenWithBrowserOrder(Struktur inputStruktur)
      {
         // setzt die Kinder in Struktur in die selbe Reihenfolge wie im Browser
         // geht jetzt auch mit Komponentenanordnungen

         try
         {
            //Debug.WriteLine("AlignChildrenWithBrowserOrder: " + inputStruktur.DisplayName);

            BrowserPane browserPane = null; // mActiveAsm.BrowserPanes
            foreach (BrowserPane brPane in inputStruktur.SourceDocument.BrowserPanes)
            {
               if (brPane.InternalName == "AmBrowserArrangement")
               {
                  browserPane = brPane;
                  break;
               }
            }

            if (browserPane != null)
            {
               BrowserNode topN = browserPane.TopNode;
               int i = 0;
               TraverseBrowser(topN.BrowserNodes, ref inputStruktur, ref i);

               // nach BrowserOrder sortieren
               inputStruktur.Children.Sort((Struktur a, Struktur b) => a.BrowserOrder.CompareTo(b.BrowserOrder));
            }
         }
         catch (Exception ex) { Debug.WriteLine($"Fehler AlignChildrenWithBrowserOrder: {ex}"); }
      }

      private void TraverseBrowser(BrowserNodesEnumerator ChildNodes, ref Struktur inputStruktur, ref int i)
      {
         // brauchts  für Komponentenanordnungnen
         // gibt einen Fehler bei 'Anmerkungen' weil man das NativeObject nicht richtig idntifizieren kann. Es
         // geht wohl nur über das Label:Anmerkungen, was dann aber in einer anderen Sprache nicht funktioniert. Daher mit Try 

         foreach (BrowserNode childNode in ChildNodes)
         {
            // Ausgabe für DEBUG
            //Debug.WriteLine($"BrowserNode: {childNode.BrowserNodeDefinition.Label}");

            try
            {
               // 'Anmerkungen' überspringen weil da die Abfrage nach NativeObject einen Fehler gibt 
               if (childNode.BrowserNodeDefinition.Label == "Anmerkungen") continue;

               // Ausgabe für DEBUG
               //if (childNode.NativeObject != null)
               //   Debug.WriteLine($"  NativeObject: {Information.TypeName(childNode.NativeObject)}");
               //else
               //   Debug.WriteLine("  NativeObject: Nothing");

               if (childNode.NativeObject is ComponentOccurrence)
               {
                  ComponentOccurrence nodeOcc = (ComponentOccurrence)childNode.NativeObject;
                  Document nodeDoc = (Document)nodeOcc.Definition.Document;

                  foreach (Struktur childStr in inputStruktur.Children)
                  {
                     if (childStr.SourceFullFileName == nodeDoc.FullFileName)
                     {
                        childStr.BrowserOrder = i;
                        // Debug.WriteLine("  BrowserOrder gefunden: " & childStr.DisplayName & " i:" & i)
                        break;
                     }
                  } // childStr
               }
               else if (childNode.NativeObject is OccurrencePattern || childNode.NativeObject is OccurrencePatternElement)
                  TraverseBrowser(childNode.BrowserNodes, ref inputStruktur, ref i);
               i += 1;
            }
            catch (Exception ex) { Debug.WriteLine($"Fehler TraverseBrowser: {ex}"); }
         }
      }

      internal ZusatzProp GetZusatzProp(string name)
      {
         ZusatzProp match = null;
         match = ZusatzProps.Find(zp => zp.Name == name);
         return match;
      }

      internal virtual void OnStatusChanged(StrukturEventArgs e)
      {
         StatusChanged?.Invoke(this, e);
      }
           
      #endregion

      #region InfoObject und Properties

      internal virtual string CopyBaseFileName { get; set; } = ""; // der Grundname der neuen Datei wie G618-1-0123
      internal virtual string CopyBasePath { get; set; } = "";       // der Grundname des neuen Pfades für iam ipt dwg idw; da wird dann noch der SubPfadVonIni und SubPfadVonListe angehängt
      internal virtual string CopyPath { get => System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, GetSubPfadFüriPartMember); }   // der GrundPfad inkl sämtlicher SubPfade

      internal virtual Document CopyModelDocument { get; set; }        // das kopierte Modell
      internal virtual string SourceExtension { get => System.IO.Path.GetExtension(SourceFullFileName); }
      internal virtual bool HasDWG { get => (System.IO.File.Exists(GetSourceDWGFullFileName()) || DwgPaths.Length > 0); }
      internal virtual bool HasIDW { get => (System.IO.File.Exists(GetSourceIDWFullFileName()) || IdwPaths.Length > 0); }
      internal virtual string GetSourceDWGFullFileName() // war private
      {
         return System.IO.Path.ChangeExtension(SourceFullFileName, "dwg");
      }

      internal virtual string GetSourceIDWFullFileName()
      {
         return System.IO.Path.ChangeExtension(SourceFullFileName, "idw");
      }

      internal virtual string GetCopyModelFullFileName()
      {
         if (!string.IsNullOrEmpty(CopyBaseFileName))
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, GetSubPfadFüriPartMember, CopyBaseFileName) + SourceExtension; // wenn subPfad leer ist dann wird es einfach ignoriert, CopyPath darf aber nicht null sein
         else
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, GetSubPfadFüriPartMember, SourceFileNameWithoutExt) + SourceExtension; // wenn CopyBaseFileName leer ist, dann alten Namen weiterverwenden
      }

      internal virtual string GetCopyDWGFullFileName()
      {
         if (!string.IsNullOrEmpty(CopyBaseFileName))
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, CopyBaseFileName) + ".dwg";
         else
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, SourceFileNameWithoutExt) + ".dwg"; // wenn CopyBaseFileName leer ist, dann alten Namen weiterverwenden
      }

      internal virtual string GetCopyIDWFullFileName()
      {
         if (!string.IsNullOrEmpty(CopyBaseFileName))
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, CopyBaseFileName) + ".idw";
         else
            return System.IO.Path.Combine(CopyBasePath, SubPfadVonIni, SubPfadVonListe, SourceFileNameWithoutExt) + ".idw";
      }

      internal virtual bool CopyModelFileAlreadyExists { get => System.IO.File.Exists(GetCopyModelFullFileName()); }
      internal virtual bool CopyDWGFileAlreadyExists { get => System.IO.File.Exists(GetCopyDWGFullFileName()); }
      internal virtual bool CopyIDWFileAlreadyExists { get => System.IO.File.Exists(GetCopyIDWFullFileName()); }
      internal virtual string SourceFullFileName { get; }
      internal virtual string SourceFileName { get => System.IO.Path.GetFileName(SourceFullFileName); }
      internal virtual string SourceFileNameWithoutExt { get => System.IO.Path.GetFileNameWithoutExtension(SourceFullFileName); }
      internal virtual string DisplayName { get; }
      internal virtual string WorkSpacePath { get => ProjMgr.ActiveDesignProject.WorkspacePath; }// Aufpassen, da kann mal nix rauskommen wenn kein Pfad gesetzt ist -> siehe pp StücklistenExport
      internal virtual string StatusText
      {
         get
         {
            return mStatusText;
         }
         set
         {
            mStatusText = value;
            if (!string.IsNullOrEmpty(value))
            {
               Debug.WriteLine($"neuerStatus [{SourceFileName}]: " + mStatusText);
               mStatusCollection.Add(value);
            }
         }
      }
      internal virtual string StatusStrings
      {
         get
         {
            string txt = "";
            foreach (string s in mStatusCollection)
               txt += s + "\n";
            if (txt.Length > 0)
               txt = txt.Remove(txt.LastIndexOf("\n"), 1);
            return txt;
         }
      }
      internal virtual StatusInfo Status { get; set; } = StatusInfo.EmptyStatusEnum;
      internal virtual bool ErrorOccurred { get; set; } = false;
      internal virtual Document SourceDocument { get; }
      internal virtual List<Struktur> Children { get; } = new List<Struktur>();
      internal virtual List<Struktur> Parents { get; } = new List<Struktur>();
      internal virtual List<StrukturProxy> StrukturChildren { get; set; } = new List<StrukturProxy>();
      internal virtual bool HasChildren { get => Children.Count > 0 ? true : false; }
      internal virtual bool IsTopLevelAssembly { get => Parents == null ? true : false; }
      internal virtual DocumentTypeEnum DocumentTypEnum { get; }
      internal virtual List<Struktur> AllChildren
      {
         get
         {
            List<Struktur> result = new List<Struktur>();
            CollectAllChildren(ref result, this);
            return result;
         }
      }
      internal virtual List<Struktur> AllStruktsFromTopLevel
      {
         get
         {
            List<Struktur> result = new List<Struktur>();
            Struktur topLevelStrukt = GetTopLevelStructure();
            if (topLevelStrukt != null)
            {
               result.Add(topLevelStrukt);
               CollectAllChildren(ref result, topLevelStrukt);
            }
            return result;
         }
      }
      internal virtual List<Struktur> SelectedChildren
      {
         get
         {
            List<Struktur> result = new List<Struktur>();
            foreach (Struktur c in Children)
            {
               // Kind einfügen
               if (c.DocumentTypEnum == DocumentTypeEnum.kBaugruppe || c.DocumentTypEnum == DocumentTypeEnum.kSchweissBaugruppe)
                  if (!result.Contains(c)) result.Add(c);

               // Kindeskinder einfügen
               foreach (Struktur cc in c.AllChildren)
                  if ((cc.DocumentTypEnum == DocumentTypeEnum.kBaugruppe || cc.DocumentTypEnum == DocumentTypeEnum.kSchweissBaugruppe))
                     if (!result.Contains(cc)) result.Add(cc);
            }
            return result;
         }
      }
      internal virtual bool Checked { get => CheckState == CheckState.Unchecked ? false : true; }
      internal virtual int Anzahl { get; private set; } = 0;
      internal virtual DrawingTypeEnum DrawingImageEnum { get; }
      internal virtual int BrowserOrder { get; set; } = 0;
      internal virtual CheckState CheckState { get; set; }
      internal virtual bool CopyBaseNameAlreadyExists { get; set; } = false;
      internal virtual bool CopyBaseNameHasBadChars { get; set; } = false;
      internal virtual string ZusatzPropName { get; set; } = "";
      internal virtual string ZusatzPropValue { get; set; } = "";
      internal virtual string SubPfadVonListe { get; set; } = "";
      internal virtual string SubPfadVonIni { get; set; } = "";
      internal virtual string SubPfadFüriPartMember { get; set; } = "";
      internal virtual bool UseiPartSubPfad { get; set; } = true; // wenn 'OrdnerStuktur beibehalten' dann auf false setzen weil da ja schon der UnterOrdner richtig gesetzt wird
      internal virtual string GetSubPfadFüriPartMember { get { return UseiPartSubPfad ? SubPfadFüriPartMember : ""; } }
      internal virtual string[] DwgPaths { get; private set; } = new string[] { };
      internal virtual string[] IdwPaths { get; private set; } = new string[] { };
      internal virtual bool IsSearchResult { get; set; } = false; // wird von FormatCell gesetzt und brauchts für die Auswahl bei Hervorheben
      internal virtual bool Separieren { get; set; } = false;
      internal virtual bool SeparierenKonflikt { get; set; } = false;
      internal virtual bool IPartKonflikt { get; set; } = false;
      internal virtual bool ZeichnungSuchen { get; private set; } = false; // brauchts evt gar nicht mehr
      internal virtual string ID { get; private set; } //= Guid.NewGuid();  // darf hier nicht gesetzt werden sondern nur im Konstruktor
      internal virtual bool KopieWiederverwenden   // unterdrückt den Fehler wenn die Kopie schon existiert und verwendet stattdessen die Kopie
      {
         get => mKopieWiederverwenden;
         set
         {
            if (value)
            {
               if (CopyModelFileAlreadyExists)
                  mKopieWiederverwenden = true;
            }
            else
               mKopieWiederverwenden = false;

            CheckForKonflikte();
         }
      }
      internal virtual string GetIntendedCopyBaseFileName()  // brauchts für CheckDuplicates beim Separieren weil da nur nach CopyBaseFileName unterschieden wird und der aber beim Separieren leer sein kann
      {
         if (string.IsNullOrEmpty(CopyBaseFileName))
            return SourceFileNameWithoutExt; // CopyBaseName ist noch nicht gesetzt: SourceBaseName liefern zum Suchen nach Doppelten beim Separieren
         else
            return CopyBaseFileName;
      }
      internal virtual bool WirdNeueDatei { get => Checked && !KopieWiederverwenden; }
      internal virtual List<ZusatzProp> ZusatzProps { get; set; } = new List<ZusatzProp>();
      internal virtual bool IsKaufTeil { get; private set; } = false;  // für Filter
      internal virtual bool IsPhantomTeil { get; private set; } = false;  // für Filter

      #endregion
   }

   internal class StrukturEventArgs : EventArgs
   {
      // brauchts für die Signatur der automatisch erstellten Events
      // hab ich mal angelegt und kann später mit Eigenschaften gefüllt werden
   }

   internal class ZusatzProp
   {
      public ZusatzProp(string propName)
      {
         Name = propName;
      }
      internal string Name { get; private set; }
      internal object Wert { get; set; }
      internal bool Modified { get; set; } = false;

   }

   /*
    * 
    * */


   //internal class TreeChild  // wird wegen Vererbung mit StrukturChild nicht mehr verwendet
   //{
   //   internal event StatusChangedEventHandler StatusChanged;

   //   internal delegate void StatusChangedEventHandler(Struktur Sender);

   //   internal TreeChild(Struktur parentStruktur, Struktur childStruktur)
   //   {
   //      ChildStruktur = childStruktur;
   //      ParentStruktur = parentStruktur;
   //      ChildStruktur.StatusChanged += delegate { StatusChanged?.Invoke(this.ChildStruktur); }; // schauen ob das passt -> mit Invoke gehts ohne Fehler
   //   }

   //   internal Struktur ChildStruktur { get; }
   //   internal Struktur ParentStruktur { get; }
   //}


   //internal class StrukturComparer : IEqualityComparer<Struktur>
   //{
   //   // https://docs.microsoft.com/de-de/dotnet/api/system.collections.generic.iequalitycomparer-1?view=netcore-3.1
   //   // brauchts gar net weil Equals implementiert ist

   //   public new bool Equals(Struktur x, Struktur y)
   //   {
   //      if (x.SourceFullFileName == y.SourceFullFileName)
   //         return true;
   //      else
   //         return false;
   //      throw new NotImplementedException();
   //   }

   //   public new int GetHashCode(Struktur obj)
   //   {
   //      return obj.SourceFullFileName.GetHashCode();
   //      throw new NotImplementedException();
   //   }
   //}
}


// SCHUTT
// Baugruppenstruktur für Selection aufbauen
// Das ist nur eine flache Struktur. Jedes Teil kennt seine Eltern und jede Gruppe kennt seine Kinder
//if (Selection.Count > 0)
//{
//   this.Children.Clear();
//this.mParents = null;
//foreach (Document selDoc in Selection)
//{
//   Debug.WriteLine($"this: {this.SourceFileName}; Selection: {selDoc.FullFileName}");
//   Struktur selStr = new Struktur(selDoc);
//   // erst mal Selection als Kind zuweisen
//   this.AddChild(selStr);
//   // Kinder finden
//   if (selDoc.DocumentType == Inventor.DocumentTypeEnum.kAssemblyDocumentObject)
//   {
//      this.GetChildren(selStr, this);
//      // Eltern der Kinder finden
//      foreach (Struktur childStr in selStr.Children)
//         GetParents(childStr, this);
//   }
//   // Eltern finden
//   this.GetParents(selStr, this);
//   // nach Browserreihenfolge sortieren
//   this.AlignChildrenWithBrowserOrder(this);
//}
//}

//internal void GetChildren(Struktur inputStr, Struktur TopLevelStrukt)
//{
//   // für Selection die Kinder finden
//   // bei Duplikaten die selbe Struktur verwenden weil ja immer dieselbe Datei dahinter setckt

//   AssemblyDocument asmDoc = (AssemblyDocument)inputStr.SourceDocument;
//   foreach (Document childDoc in asmDoc.ReferencedDocuments)
//   {
//      //Debug.WriteLine("GetChildren: " + childDoc.FullFileName);
//      Struktur s = null;
//      s = TopLevelStrukt.AllChildren.Find(f => f.SourceFullFileName == childDoc.FullFileName);
//      //s = inputStr.AllStruktsFromTopLevel.Find(f => f.SourceFullFileName == childDoc.FullFileName);
//      if (s != null)
//         inputStr.AddChild(s);
//      else
//         inputStr.AddChild(new Struktur(childDoc));
//   }

//   // Kinder nach Browserreihenfoge sortieren
//   AlignChildrenWithBrowserOrder(inputStr);

//   // geordnete TreeKinder erstellen
//   inputStr.Children.ForEach(child => inputStr.TreeChildren.Add(new TreeChild(child)));
//}

//internal void GetParents(Struktur inputStr, Struktur TopLevelStrukt)
//{
//   // für Selection die Eltern finden

//   foreach (Document parentDoc in inputStr.SourceDocument.ReferencingDocuments)
//   {
//      Debug.WriteLine("GetParents: " + parentDoc.FullFileName);
//      Struktur s = null;
//       s = TopLevelStrukt.AllChildren.Find(f => f.SourceFullFileName == parentDoc.FullFileName);
//    // s = inputStr.AllStruktsFromTopLevel.Find(f => f.SourceFullFileName == parentDoc.FullFileName);
//      if (s != null)
//         if (!(inputStr.Parents.Contains(s))) inputStr.AddParent(s);
//         else
//         {
//            Struktur newStrukt = new Struktur(parentDoc);
//            if (!(inputStr.Parents.Contains(newStrukt))) inputStr.AddParent(newStrukt);
//         }

//   }
//}

