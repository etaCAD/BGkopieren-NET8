using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
//using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Inventor;
using Microsoft.VisualBasic;
using Utilities;

namespace BGkopierenC
{
   internal class StrukturProxy : Struktur  // das ist noch nicht fertig, funktioniert aber schon teilweise
   {
      // Jedes Element im TreeLV muss ein separates Objekt sein.
      // Struktur ist der Master und im Baum wird dann in jeder Zeile ein StrukturProxy angezeigt, der sozusagen eine Kopie der ursprünglichen Struktur ist
      // Die Eigenschaften und Methoden sind überschrieben und wirken sich dann auf die jeweilige zugrunde liegende Struktur aus. Ableitung wegen Polymorphie

      // Events: https://docs.microsoft.com/de-de/dotnet/csharp/programming-guide/events/how-to-raise-base-class-events-in-derived-classes

      //public delegate void ReplacedByCloneEventHandler(StrukturChild sender);
      //public event ReplacedByCloneEventHandler ReplacedByClone;    // wird ausgelöst, wenn sich der Bearbeitungsstatus ändert
      internal event EventHandler<StrukturProxyEventArgs> ReplacedByClone;

      public StrukturProxy(StrukturProxy parentStruktur, Struktur basisStruktur) : base()
      {
         // Debug.WriteLine($"New StrukturChild Parent: {parentStruktur?.DisplayName} ({parentStruktur?.ID}) | Basis: {basisStruktur.DisplayName} ({basisStruktur.ID})");

         ParentStruktur = parentStruktur;
         BasisStruktur = basisStruktur;
         OriginalStruktur = basisStruktur;  // OriginalStruktur evt über ID wiederfinden

         string id = Guid.NewGuid().ToString();
         StrukturChildID = id.Substring(id.Length - 5, 5);  // da reichen 5 Stellen sonst wirds zu unübersichtlich zum Debuggen

         Debug.WriteLine($"parentStruktur: {Information.TypeName(parentStruktur)}");
         Debug.WriteLine($"New StrukturChild ({StrukturChildID}) Parent: {parentStruktur?.DisplayName} ({parentStruktur?.ID}) | Basis: {basisStruktur.DisplayName} ({basisStruktur.ID})");

         //// Subscribe to the base class event.
         basisStruktur.StatusChanged += this.HandleStatusChanged; //brauchts hier wahrscheinlich nicht
      }

      internal StrukturProxy ParentStruktur { get; }

      internal Struktur BasisStruktur { get; private set; }

      internal Struktur OriginalStruktur { get; private set; }  // zum Zurücksetzen nach Separieren und auslesen der Eltern zum Prüfen auf SeparierenKonflikte

      internal override Inventor.Application InvApp { get => BasisStruktur.InvApp; }
      internal override DesignProjectManager ProjMgr { get => BasisStruktur.ProjMgr; }
      internal override string CopyBaseFileName { get { return BasisStruktur.CopyBaseFileName; } set { BasisStruktur.CopyBaseFileName = value; } } // der Grundname der neuen Datei wie G618-1-0123
      internal override string CopyBasePath { get { return BasisStruktur.CopyBasePath; } set { BasisStruktur.CopyBasePath = value; } } // der Grundname des neuen Pfades für iam ipt dwg idw; da wird dann noch der SubPfadVonIni und SubPfadVonListe angehängt
      internal override string CopyPath { get => BasisStruktur.CopyPath; } // der GrundPfad inkl sämtlicher SubPfade
      internal override Document CopyModelDocument { get => BasisStruktur.CopyModelDocument; set { BasisStruktur.CopyModelDocument = value; } } // das kopierte Modell
      internal override string SourceExtension { get => BasisStruktur.SourceExtension; }
      internal override bool HasDWG { get => BasisStruktur.HasDWG; }
      internal override bool HasIDW { get => BasisStruktur.HasIDW; }
      internal override string GetSourceDWGFullFileName() { return BasisStruktur.GetSourceDWGFullFileName(); }
      internal override string GetSourceIDWFullFileName() { return BasisStruktur.GetSourceIDWFullFileName(); }
      internal override string GetCopyModelFullFileName() { return BasisStruktur.GetCopyModelFullFileName(); }
      internal override string GetCopyDWGFullFileName() { return BasisStruktur.GetCopyDWGFullFileName(); }
      internal override string GetCopyIDWFullFileName() { return BasisStruktur.GetCopyIDWFullFileName(); }
      internal override bool CopyModelFileAlreadyExists { get => BasisStruktur.CopyModelFileAlreadyExists; }
      internal override bool CopyDWGFileAlreadyExists { get => BasisStruktur.CopyDWGFileAlreadyExists; }
      internal override bool CopyIDWFileAlreadyExists { get => BasisStruktur.CopyIDWFileAlreadyExists; }
      internal override string SourceFullFileName { get => BasisStruktur.SourceFullFileName; }
      internal override string SourceFileName { get => BasisStruktur.SourceFileName; }
      internal override string SourceFileNameWithoutExt { get => BasisStruktur.SourceFileNameWithoutExt; }
      internal override string DisplayName { get => BasisStruktur.DisplayName; }
      internal override string WorkSpacePath { get => BasisStruktur.WorkSpacePath; }
      internal override string StatusText { get => BasisStruktur.StatusText; set { BasisStruktur.StatusText = value; } }  // Wert muss hier in Basis geschrieben werden
      internal override string StatusStrings { get => BasisStruktur.StatusStrings; }
      internal override StatusInfo Status { get => BasisStruktur.Status; set { BasisStruktur.Status = value; } }  // Wert muss hier in Basis geschrieben werden
      internal override bool ErrorOccurred { get => BasisStruktur.ErrorOccurred; set { BasisStruktur.ErrorOccurred = value; } }
      internal override Document SourceDocument { get => BasisStruktur.SourceDocument; }
      internal override List<Struktur> Children { get => BasisStruktur.Children; }
      internal override List<Struktur> Parents { get => BasisStruktur.Parents; }
      //internal List<TreeChild> TreeChildren { get; } = new List<TreeChild>();
      internal override List<StrukturProxy> StrukturChildren { get; set; } = new List<StrukturProxy>();  //{ get => ChildStruktur.StrukturChildren; }
      internal override bool HasChildren { get => StrukturChildren.Count > 0; } //{ get => ChildStruktur.HasChildren; }
      internal override bool IsTopLevelAssembly { get => BasisStruktur.IsTopLevelAssembly; }
      internal override DocumentTypeEnum DocumentTypEnum { get => BasisStruktur.DocumentTypEnum; }
      internal override List<Struktur> AllChildren { get => BasisStruktur.AllChildren; }
      internal override List<Struktur> AllStruktsFromTopLevel { get => BasisStruktur.AllStruktsFromTopLevel; }
      internal override bool Checked { get => BasisStruktur.Checked; }
      internal override int Anzahl { get => BasisStruktur.Anzahl; }
      internal override DrawingTypeEnum DrawingImageEnum { get => BasisStruktur.DrawingImageEnum; }
      internal override int BrowserOrder { get => BasisStruktur.BrowserOrder; }
      internal override CheckState CheckState { get => BasisStruktur.CheckState; set => BasisStruktur.CheckState = value; }
      internal override bool CopyBaseNameAlreadyExists { get => BasisStruktur.CopyBaseNameAlreadyExists; set { BasisStruktur.CopyBaseNameAlreadyExists = value; } }
      internal override bool CopyBaseNameHasBadChars { get => BasisStruktur.CopyBaseNameHasBadChars; set { BasisStruktur.CopyBaseNameHasBadChars = value; } }
      internal override string ZusatzPropName { get => BasisStruktur.ZusatzPropName; set { BasisStruktur.ZusatzPropName = value; } }
      internal override string ZusatzPropValue { get => BasisStruktur.ZusatzPropValue; set { BasisStruktur.ZusatzPropValue = value; } }
      internal override string SubPfadVonListe { get => BasisStruktur.SubPfadVonListe; set { BasisStruktur.SubPfadVonListe = value; } }
      internal override string SubPfadVonIni { get => BasisStruktur.SubPfadVonIni; set { BasisStruktur.SubPfadVonIni = value; } }
      internal override bool UseiPartSubPfad { get => BasisStruktur.UseiPartSubPfad; set { BasisStruktur.UseiPartSubPfad = value; } }
      internal override string[] DwgPaths { get => BasisStruktur.DwgPaths; }
      internal override string[] IdwPaths { get => BasisStruktur.IdwPaths; }
      internal override bool IsSearchResult { get => BasisStruktur.IsSearchResult; set => BasisStruktur.IsSearchResult = value; }
      internal override bool Separieren // noch nicht ganz getestet wie sich das mit dem neuen StrukturChild verhält
      {
         get { return BasisStruktur.Separieren; }
         set
         {
            if (value)
            {
               // Position von Child merken um den Klon später wieder an der richtigen Stelle einzusetzen
               //int pos = this.ParentStruktur.StrukturChildren.FindIndex(c => c.BasisStruktur.Equals(BasisStruktur));
               //Debug.WriteLine($"Separieren Child an Pos: {pos}");
               //if (pos >= 0) // wenn nix gefunden ist pos -1
               //{
               Struktur cloneStruktur = this.BasisStruktur.Clone(ParentStruktur.BasisStruktur); // erstmal die Quelle klonen

               //// fürs Debuggen kann man hier schon die Eltern und Kinder berichtigen
               //if (false)
               //{
               //   // Kindern neue ElternStruktur mitteilen  // das stimmt noch nicht weil man da das ursprüngliche Elternteil noch entfernen muss;
               //   // evt schauen wo das Teil überall verbaut ist // wenn es das einzige Elternteil ist, dann austauschen, sonst ergänzen
               //   foreach (Struktur child in cloneStruktur.AllChildren)
               //   {
               //      // Falls das Kind bereits separiert wird -> alte Eltern löschen
               //      if (child.Separieren)
               //         child.Parents.Clear();

               //      // neue Eltern zuweisen
               //      child.AddParent(cloneStruktur);
               //   }

               //   if (ParentStruktur.Separieren)
               //   {
               //      // wenn ElternStruktur separieren dann Bezug zu alten Eltern entfernen
               //      // ich denke das passt
               //      cloneStruktur.Parents.Clear();
               //      cloneStruktur.AddParent(ParentStruktur);
               //   }
               //   else
               //   {
               //      // Kind von Eltern löschen
               //      // ParentStruktur.StrukturChildren.RemoveAt(pos);
               //      // Klon an alter Position wieder einfügen  // das ist falsch weil der Proxy ja schon existiert und man nur die Base austauschen muss
               //      //ParentStruktur.StrukturChildren.Insert(pos, new StrukturChild(ParentStruktur, cloneStruktur));
               //   }
               //}

               BasisStruktur = cloneStruktur;

               // Event feuern damit Form weiß dass es ein neues Element gibt und auf die Statusmeldungen regieren kann
               ReplacedByClone?.Invoke(this, new StrukturProxyEventArgs());

               // fürs Debuggen kann man hier schon die Eltern und Kinder berichtigen
               if (false) Separiere();

               // neuen Pfad setzen -> wird beim Klonen schon gemacht  könnte hier aber auch über NewNameManager.PutNewPath gemacht werden
               //}
            }
            else
            {
               // sonst noch was machen, evt. ChildStruktur zurücksetzen
               // evt. OriginalStruktur über SourceFullFileName suchen und wieder zurücksetzen 
               // Eltern evt mitteilen dass sie ein neues Kind haben
               // Das kommt aber erst alles mal später
               this.BasisStruktur = OriginalStruktur;

            }
            BasisStruktur.Separieren = value;

            // prüfen ob Separieren-Konflikte auftreten
            CheckForSeparierenKonflikt();

            CheckForKonflikte();
         }
      }
      internal override bool ZeichnungSuchen { get => BasisStruktur.ZeichnungSuchen; }
      internal override string ID { get => BasisStruktur.ID; }
      internal string StrukturChildID { get; }
      internal override bool KopieWiederverwenden
      {
         get => BasisStruktur.KopieWiederverwenden;
         set => BasisStruktur.KopieWiederverwenden = value;
      }
      internal override bool WirdNeueDatei { get => BasisStruktur.WirdNeueDatei; }
      //internal override clsiProperties iProps { get => BasisStruktur.iProps; }
      internal override List<ZusatzProp> ZusatzProps { get => BasisStruktur.ZusatzProps;  }
      internal override bool IsKaufTeil { get => BasisStruktur.IsKaufTeil;  }  // für Filter
      internal override bool IsPhantomTeil { get => BasisStruktur.IsPhantomTeil; }  // für Filter

      internal override void SetNewParent(bool onlyCopy)
      {
         //BasisStruktur.SetNewParent();
         // merkt sich das neue ElternTeil wenn Struktur kopiert wird
         if (Separieren)
         {
            // wenn separieren, dann gibt's nur ein Parent
            Struktur pStr = ParentStruktur.BasisStruktur;
            if (pStr.Checked)
               mNewParents.Add(pStr.GetCopyModelFullFileName());
            else
               if (!onlyCopy) mNewParents.Add(pStr.SourceFullFileName);
         }
         else
         {
            if (Parents != null)
            {
               foreach (Struktur pStr in Parents)
               {
                  if (pStr.Checked)
                     mNewParents.Add(pStr.GetCopyModelFullFileName()); // wenn Eltern kopiert wird, dann KopieName merken
                  else
                     if (!onlyCopy) mNewParents.Add(pStr.SourceFullFileName); // sonst Eltern direkt merken
               }
            }
         }
      }
      internal override string GetIntendedCopyBaseFileName() { return BasisStruktur.GetIntendedCopyBaseFileName(); }
      internal override void OnStatusChanged(StrukturEventArgs e)
      {
         base.OnStatusChanged(e);
      }
      private void HandleStatusChanged(object sender, StrukturEventArgs e)
      {
         if (sender is Struktur str)
         {
            // Diagnostic message for demonstration purposes.
            Debug.WriteLine($"Received event von Struktur {str.DisplayName}");
         }
      }
      internal void CreateStrukturChildren(StrukturProxy parent)  // evt parameterlos machen weil ja schon alles vorhanden ist
      {
         //str.Children.ForEach(child => str.StrukturChildren.Add(new StrukturChild(str, child)));

         foreach (Struktur child in parent.BasisStruktur.Children)
         {
            //StrukturChild sc = new StrukturChild(parent.BasisStruktur, child);
            StrukturProxy sc = new StrukturProxy(parent, child); //  zum testen
            parent.StrukturChildren.Add(sc);
            parent.BasisStruktur.StrukturChildren.Add(sc);// = parent.StrukturChildren; // evt ist das nicht so gut, weil sich Änderungen nicht synchron übertragen??
                                                          //parent.BasisStruktur.StrukturChildren = parent.StrukturChildren;

            if (sc.BasisStruktur.HasChildren)
               CreateStrukturChildren(sc);
         }
      }
      internal List<StrukturProxy> AllStrukturProxies
      {
         get
         {
            List<StrukturProxy> result = new List<StrukturProxy>();
            //Struktur topLevelStrukt = GetTopLevelStructure();
            //if (topLevelStrukt != null)
            //{
            result.Add(this);
            CollectAllProxyChildren(ref result, this);

            return result;
            //Struktur topLevelStrukt = GetTopLevelStructure();
            //if (topLevelStrukt != null)
            //{
            //   result.Add(topLevelStrukt);
            //   CollectAllChildren(ref result, topLevelStrukt);
            //}
            //return result;
         }
      }
      private void CollectAllProxyChildren(ref List<StrukturProxy> children, StrukturProxy childStrukt)  // hier noch StrukturChildren sammeln
      {
         foreach (StrukturProxy sc in childStrukt.StrukturChildren)
         {
            //Struktur str = sc.ChildStruktur;
            if (!children.Contains(sc)) children.Add(sc);

            if (sc.StrukturChildren.Count > 0)
               CollectAllProxyChildren(ref children, sc);
         }
      }

      internal void Separiere()
      {
         // führt die zugehörigen SeparierOperationen aus wenn Start gedrück wird
         // Eltern und Kinder über separieren informieren
         // BasisStruktur ist da schon der Klon

         if (Separieren) // auf Nummer sicher gehen, dann kann mit den Normalen nix passieren
         {
            foreach (Struktur child in BasisStruktur.AllChildren)
            {
               // Falls das Kind bereits separiert wird -> alte Eltern löschen
               if (child.Separieren)
                  child.Parents.Clear();

               // neue Eltern zuweisen
               child.AddParent(BasisStruktur);
            }

            if (ParentStruktur.Separieren)
            {
               // wenn ElternStruktur separieren dann Bezug zu alten Eltern entfernen
               // ich denke das passt
               BasisStruktur.Parents.Clear();
               BasisStruktur.AddParent(ParentStruktur);
            }
            else
            {
               // Kind von Eltern löschen
               // ParentStruktur.StrukturChildren.RemoveAt(pos);
               // Klon an alter Position wieder einfügen  // das ist falsch weil der Proxy ja schon existiert und man nur die Base austauschen muss
               //ParentStruktur.StrukturChildren.Insert(pos, new StrukturChild(ParentStruktur, cloneStruktur));

               // OriginalStruktur mitteilen, dass eine Eltern-Struktur entfernt werden muss
               OriginalStruktur.RemoveParent(ParentStruktur.BasisStruktur);  // funktioniert
            }
         }

      }

      internal override bool SeparierenKonflikt
      {
         get => BasisStruktur.SeparierenKonflikt;
         set
         {
            BasisStruktur.SeparierenKonflikt = value; // da wird die Basisstruktur nicht erreicht wie ich mir das vorstelle???
                                                      // this.SeparierenKonflikt = value;
         }
      }

      internal override bool IPartKonflikt { get => BasisStruktur.IPartKonflikt; set => BasisStruktur.IPartKonflikt = value; }
      internal override void ClearStatus()
      {
         BasisStruktur.ClearStatus();
      }

      private void CheckForSeparierenKonflikt()
      {
         return;  // funktioniert nicht so wie ich es mir vorstelle. Daher wird es erst mal ignoriert
         try
         {
            // es gibt Probleme, wenn Separieren, aber ElternStr !Separieren und mehr als eine ElternStruktur hat und diese unterschiedliche Eltern hat
            List<Struktur> separierte = AllStruktsFromTopLevel.FindAll(s => s.Separieren);//&& s.Checked);
            List<Struktur> andere = AllStruktsFromTopLevel.FindAll(s => !s.Separieren);
            Debug.WriteLine($"CheckForSeparierenKonflikt Anzahl Separien:{separierte.Count}; Andere:{andere.Count}");

            foreach (Struktur s in separierte)
            {
               // jeweils Eltern finden, die nicht separiert werden
               if (s is StrukturProxy sp)
               {
                  List<Struktur> unseparierteParents = sp.OriginalStruktur.Parents.FindAll(p => !p.Separieren);

                  // wenn Eltern unterschiedliche Eltern haben gibts Probleme
                  List<Struktur> grossEltern = new List<Struktur>();

                  foreach (Struktur p in unseparierteParents)
                  {
                     if (p.Parents != null)
                        foreach (Struktur gp in p.Parents)
                        {
                           if (!grossEltern.Contains(gp)) grossEltern.Add(gp);
                        }
                  }

                  if (grossEltern.Count > 1)
                     SeparierenKonflikt = true;
                  else
                     SeparierenKonflikt = false;
               }
            }

            andere.ForEach(s => s.SeparierenKonflikt = false);
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Struktur.CheckForSeparierenKonflikt: " + ex.Message);
         }
      }
   }

   internal class StrukturProxyEventArgs : EventArgs
   {

   }
}


/* Spearieren bevor ich eine eigene Funktion gemacht habe 2022-01-28
 *  internal override bool Separieren // noch nicht ganz getestet wie sich das mit dem neuen StrukturChild verhält
      {
         get { return BasisStruktur.Separieren; }
         set
         {
            if (value)
            {
               // Position von Child merken um den Klon später wieder an der richtigen Stelle einzusetzen
               //int pos = this.ParentStruktur.StrukturChildren.FindIndex(c => c.BasisStruktur.Equals(BasisStruktur));
               //Debug.WriteLine($"Separieren Child an Pos: {pos}");
               //if (pos >= 0) // wenn nix gefunden ist pos -1
               //{
                  Struktur cloneStruktur = this.BasisStruktur.Clone(ParentStruktur.BasisStruktur); // erstmal die Quelle klonen

                  // Kindern neue ElternStruktur mitteilen  // das stimmt noch nicht weil man da das ursprüngliche Elternteil noch entfernen muss;
                  // evt schauen wo das Teil überall verbaut ist // wenn es das einzige Elternteil ist, dann austauschen, sonst ergänzen
                  foreach (Struktur child in cloneStruktur.AllChildren)
                  {
                     // Falls das Kind bereits separiert wird -> alte Eltern löschen
                     if (child.Separieren)
                        child.Parents.Clear();

                     // neue Eltern zuweisen
                     child.AddParent(cloneStruktur);
                  }

                  if (ParentStruktur.Separieren)
                  {
                     // wenn ElternStruktur separieren dann Bezug zu alten Eltern entfernen
                     // ich denke das passt
                     cloneStruktur.Parents.Clear();
                     cloneStruktur.AddParent(ParentStruktur);
                  }
                  else
                  {
                     // Kind von Eltern löschen
                     // ParentStruktur.StrukturChildren.RemoveAt(pos);
                     // Klon an alter Position wieder einfügen  // das ist falsch weil der Proxy ja schon existiert und man nur die Base austauschen muss
                     //ParentStruktur.StrukturChildren.Insert(pos, new StrukturChild(ParentStruktur, cloneStruktur));
                  }

                  BasisStruktur = cloneStruktur;

                  // Event feuern damit Form weiß dass es ein neues Element gibt und auf die Statusmeldungen regieren kann
                  ReplacedByClone?.Invoke(this, new StrukturProxyEventArgs());

                  // neuen Pfad setzen -> wird beim Klonen schon gemacht  könnte hier aber auch über NewNameManager.PutNewPath gemacht werden
               //}
            }
            else
            {
               // sonst noch was machen, evt. ChildStruktur zurücksetzen
               // evt. OriginalStruktur über SourceFullFileName suchen und wieder zurücksetzen 
               // Eltern evt mitteilen dass sie ein neues Kind haben
               // Das kommt aber erst alles mal später
               this.BasisStruktur = OriginalStruktur;

            }
            BasisStruktur.Separieren = value;
         }
      }
*/
