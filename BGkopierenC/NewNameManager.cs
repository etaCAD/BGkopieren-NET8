using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.VisualBasic;
using System.Text.RegularExpressions;
using Inventor;

namespace BGkopierenC
{
   internal class NewNameManager
   {
      // kümmert sich um einen neuen CopyBaseName
      // und einen neuen Pfad

      private List<Zähler> mCounters;
      private List<Name> mNames;
      private string mPatternAsm;
      private string mPatternPart;

      internal NewNameManager(string PatternAsm, string PatternPart)
      {
         mCounters = new List<Zähler>();
         mNames = new List<Name>();

         mPatternAsm = PatternAsm;
         mPatternPart = PatternPart;

         AddPatterns(PatternAsm, Zähler.TriggerEnum.kIam);  // trigger wird nicht verwendet sondern über Muster ausgewertet
         AddPatterns(PatternPart, Zähler.TriggerEnum.kIpt); // trigger wird nicht verwendet sondern über Muster ausgewertet
      }

      private void AddPatterns(string InputString, Zähler.TriggerEnum trigger) // man könnte den Trigger iam oder ipt je nach Musterzeile übergeben. Dann spart man sich die Angabe |iam oder |ipt im Muster -> // trigger wird nicht verwendet
      {
         // evt noch Fehlerbehandlung
         // Zähler ohne explizite ID evt Nummer geben
         // überdenken, ob's den Auslöser (ipt, iam) überhaupr braucht weil es ja für ipt und iam separate Zeilen gibt

         // [C0+1:3|iam]       Zähler Beginn bei 0, Schrittweite 1, dreistellig, Auslöser iam
         // [C4+2:2|ipt;0]     Zähler Beginn bei 4, Schrittweite 2, zweistellig, Auslöser ipt, Rückstellung bei neuer Baugruppe?
         // [<C1>0+1:3|ipt]    Zähler mit ID C1, Beginn bei 0, Schrittweite 1, dreistellig, Auslöser ipt
         // [<C1>0+1:3|ipt<C2>]   Zähler wird von <C2> wieder auf 0 gesetzt ' Vorschlag

         // [N]                Alter Name
         // [N3]               drittes Zeichen
         // [N2,5]             5 Zeichen Start bei 2
         // [N2-]              beginnend beim 2. Zeichen alle bis zum Ende

         // von wekoplan
         // Dim regex As New Text.RegularExpressions.Regex("(#\sVersion=)(.+)", 
         // Text.RegularExpressions.RegexOptions.Singleline Or Text.RegularExpressions.RegexOptions.IgnoreCase Or Text.RegularExpressions.RegexOptions.CultureInvariant)

         // ' extract Tipologia Macchina and Versione GI from Codice
         // Dim codice As String = TBPartNumber.Text
         // Dim v1 As String = String.Empty
         // Dim v2 As String = String.Empty
         // Dim v3 As String = String.Empty
         // Dim v4 As String = String.Empty

         // Dim regPattern As String = "G((?<v1>\d{3})-(?<v2>\d{1,2})-(?<v3>[A-Za-z]{2})(?<v4>.+))" ' "G((?<v1>\d{3})-(?<v2>\d{1,2})-(?<v3>.{4}))"   ' '"(\\{2}|[a-zA-Z]:\\)(.*?)(\.iam|\.ipt)+"
         // Dim regex As Regex = New Regex(regPattern, RegexOptions.IgnoreCase Or RegexOptions.Singleline)
         // Dim matches As MatchCollection = regex.Matches(codice)

         // If matches.Item(0).Success Then
         // Debug.WriteLine("Match: " & matches(0).Value)                   'G393-31-ZA01 ab'
         // Debug.WriteLine("Match: " & matches(0).Groups("v1").ToString)   '393            ' Tipologia Macchina
         // Debug.WriteLine("Match: " & matches(0).Groups("v2").ToString)   '31             ' 
         // Debug.WriteLine("Match: " & matches(0).Groups("v3").ToString)   'ZA             ' Versione GI
         // Debug.WriteLine("Match: " & matches(0).Groups("v4").ToString)   '01 ab          '

         // v1 = matches(0).Groups("v1").ToString
         // v2 = matches(0).Groups("v2").ToString
         // v3 = matches(0).Groups("v3").ToString
         // v4 = matches(0).Groups("v4").ToString

         // m_iProps.SetUserProperty("Tipologia Macchina", v1, True, True)
         // m_iProps.SetUserProperty("Versione", v3, True, True)
         // End If

         // von wekoplan
         // Dim regex As New RegularExpressions.Regex("(#\sVersion=)(.+)", RegularExpressions.RegexOptions.Singleline Or RegularExpressions.RegexOptions.CultureInvariant)

         // tbNewName.Text = "test [C0+1:3|iam] blabla [C5+5:2|ipt] rest [N5+5:2|ipt]"
         // zum Testen http://regexstorm.net/tester
         // (\[C+.*?\]) findet alle Zähler [C...]
         // ohne ID
         // http://regexstorm.net/tester?p=%28%5c%5bC%2b.*%3f%5c%5d%29&i=test+%5bC0%2b1%3a3%7ciam%5d+blabla+%5bC5%2b5%3a2%7cipt%5d+rest+%5bN5%2b5%3a2%7cipt%5d&o=xncs

         // mit ID
         // (\[<*C+.*?\]) für [<C1>0+1:3|iam] und [C5+5:2|ipt]
         // http://regexstorm.net/tester?p=%28%5c%5b%3c*C%2b.*%3f%5c%5d%29&i=test+%5b%3cC1%3e0%2b1%3a3%7ciam%5d+blabla+%5bC5%2b5%3a2%7cipt%5d+rest+%5bN5%2b5%3a2%7cipt%5d&o=xncs

         string counterPattern = @"(\[<*C+.*?\])"; // mit ID '"(\[C+.*?\])" ohne ID ' die einzelnen Ausdrücke finden, hier nur die Zähler [C...]
         MatchCollection counterMatches = new Regex(counterPattern, RegexOptions.Singleline | RegexOptions.CultureInvariant).Matches(InputString);

         // ohne ID http://regexstorm.net/tester?p=%28%5c%5bN%2b.*%3f%5c%5d%29&i=test+%5bN%5d+blabla+%5bN3%5d+rest+%5bN2%2c5%5d+weiter+%5bN2-%5d&o=xncs
         // test [N] blabla [N3] rest [N2,5] weiter [N2-]
         // (\[N+.*?\])
         string namePattern = @"(\[N+.*?\])"; // ohne ID
         MatchCollection nameMatches = new Regex(namePattern, RegexOptions.Singleline | RegexOptions.CultureInvariant).Matches(InputString);

         if (counterMatches.Count > 0)
         {
            foreach (Match m in counterMatches)
            {
               // Debug.WriteLine("m: " & TypeName(m))
               Debug.WriteLine("counterMatch " + m.Value);

               // Wir haben einen Treffer den wir jetzt weiter zerlegen
               // http://regexstorm.net/tester?p=%28%3f%3cstart%3e%5cd*%29%5c%2b%28%3f%3cschritt%3e%5cd*%29%3a%28%3f%3cstellen%3e%5cd*%29%5c%7c%28%3f%3ctrigger%3eiam%7cipt%29&i=%5bC1%2b1%3a3%7ciam%5d&o=cs
               // pattern ohne ID: (?<start>\d*)\+(?<schritt>\d*):(?<stellen>\d*)\|(?<trigger>iam|ipt)

               // http://regexstorm.net/tester?p=%28%3f%3cid%3e%3cC%5cd*%3e%29%28%3f%3cstart%3e%5cd*%29%5c%2b%28%3f%3cschritt%3e%5cd*%29%3a%28%3f%3cstellen%3e%5cd*%29%5c%7c%28%3f%3ctrigger%3eiam%7cipt%29&i=%5b%3cC1%3e1%2b1%3a3%7ciam%5d&o=cs
               // pattern mit ID : (?<id><C\d*>)(?<start>\d*)\+(?<schritt>\d*):(?<stellen>\d*)\|(?<trigger>iam|ipt)

               // http://regexstorm.net/tester?p=%28%3f%3cid%3e%3cC%5cd*%3e%29*%28%3f%3cstart%3e%5cd*%29%5c%2b%28%3f%3cschritt%3e%5cd*%29%3a%28%3f%3cstellen%3e%5cd*%29%5c%7c%28%3f%3ctrigger%3eiam%7cipt%29&i=%5bC1%2b1%3a3%7ciam%5d&o=cs
               // pattern mit und ohne ID (?<id><C\d*>)*(?<start>\d*)\+(?<schritt>\d*):(?<stellen>\d*)\|(?<trigger>iam|ipt)

               // neue ZählerKlasse erstellen
               Zähler newCounter = new Zähler(m.Value, trigger);
               mCounters.Add(newCounter);
               newCounter.Ticked += CounterTicked;
            }
         }

         if (nameMatches.Count > 0)
         {
            foreach (Match m in nameMatches)
            {
               Debug.WriteLine("nameMatch " + m.Value);

               // neue NamenKlasse erstellen
               mNames.Add(new Name(m.Value));
            }
         }
      }

      private void CounterTicked(Zähler Input)
      {
         Zähler bruderZähler = GetCounterByID(Input.Id);

         // für ungetriggerten Zähler neuen Wert von extern setzen
         if (bruderZähler != null)
         {
            bruderZähler.SetNeuerWert(Convert.ToInt32(Input.Wert));
            bruderZähler.SetNeueStellen(Input.Stellen);
         }

         // ResetZähler über ID erkennen und zurücksetzen
         foreach (Zähler c in mCounters)
         {
            string inputId = Input.Id.Replace("[", "").Replace("]", ""); // die inputID kommt in eckigen Klammern daher vor Abfrage "[]" entfernen
            if (c.ResetID == inputId)
            {
               Debug.WriteLine($"NewNameManager ResetByID: Reset[{c.Muster}] By[{Input.Id }]");
               c.Reset(); // jetzt zurücksetzen
            }
         }
      }

      private Zähler GetCounterByID(string ID)
      {
         // findet den ungetriggerten Zähler mit derselben ID
         Zähler result = null;
         foreach (Zähler c in mCounters)
         {
            if (c.Id == ID && c.Trigger == Zähler.TriggerEnum.kNone)
            {
               result = c;
               break;
            }
         }
         return result;
      }

      internal void PutNewName(Struktur Struktur)
      {
         // erst mal das Pattern als neuen Namen setzen
         if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
             Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech) /* ||
             Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart) */
         {
            Struktur.CopyBaseFileName = mPatternPart;
         }

         else if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
                  Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
         {
            Struktur.CopyBaseFileName = mPatternAsm;
         }

         else if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek ||
                  Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil)
         {
            // CC und BibTeile je nach Asm oder Part behandeln
            if (Struktur.SourceDocument.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
               Struktur.CopyBaseFileName = mPatternAsm;
            else if (Struktur.SourceDocument.DocumentType == DocumentTypeEnum.kPartDocumentObject)
               Struktur.CopyBaseFileName = mPatternPart;
         }

         // Zählerausdruck durch ZählerWert ersetzen
         foreach (Zähler cnt in mCounters)
         {


            if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBauteil ||
                Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBlech) /* ||
                Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kiPart) */
            {
               if (cnt.Trigger == Zähler.TriggerEnum.kIpt)
               {
                  if (Struktur.CopyBaseFileName.Contains(cnt.Muster))
                  {
                     Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Muster, cnt.Wert);
                     cnt.Tick(); // tick = True
                  }
               }
               else if (cnt.Trigger == Zähler.TriggerEnum.kNone)
               {
                  if (Struktur.CopyBaseFileName.Contains(cnt.Id))
                     Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Id, cnt.Wert);
               }
            }
            else if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBaugruppe ||
                  Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kSchweissBaugruppe)
            {
               if (cnt.Trigger == Zähler.TriggerEnum.kIam)
               {
                  if (Struktur.CopyBaseFileName.Contains(cnt.Muster))
                  {
                     Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Muster, cnt.Wert);
                     cnt.Tick();
                  }
               }
               else if (cnt.Trigger == Zähler.TriggerEnum.kNone)
               {
                  if (Struktur.CopyBaseFileName.Contains(cnt.Id))
                     Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Id, cnt.Wert);
               }
            }
            else if (Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kBibliothek ||
                 Struktur.DocumentTypEnum == Struktur.DocumentTypeEnum.kCCTeil)
            {
               // CC und BibTeile je nach Asm oder Part behandeln
               if (Struktur.SourceDocument.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
               {
                  if (cnt.Trigger == Zähler.TriggerEnum.kIam)
                  {
                     if (Struktur.CopyBaseFileName.Contains(cnt.Muster))
                     {
                        Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Muster, cnt.Wert);
                        cnt.Tick();
                     }
                  }
                  else if (cnt.Trigger == Zähler.TriggerEnum.kNone)
                  {
                     if (Struktur.CopyBaseFileName.Contains(cnt.Id))
                        Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Id, cnt.Wert);
                  }
               }
               else if (Struktur.SourceDocument.DocumentType == DocumentTypeEnum.kPartDocumentObject)
               {
                  if (cnt.Trigger == Zähler.TriggerEnum.kIpt)
                  {
                     if (Struktur.CopyBaseFileName.Contains(cnt.Muster))
                     {
                        Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Muster, cnt.Wert);
                        cnt.Tick();
                     }
                  }
                  else if (cnt.Trigger == Zähler.TriggerEnum.kNone)
                  {
                     if (Struktur.CopyBaseFileName.Contains(cnt.Id))
                        Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(cnt.Id, cnt.Wert);
                  }
               }
            }
         } // cnt

         // NamenAusdruck durch NamenWert ersetzen
         foreach (Name n in mNames)
         {
            if (Struktur.CopyBaseFileName.Contains(n.Muster))
               Struktur.CopyBaseFileName = Struktur.CopyBaseFileName.Replace(n.Muster, n.NeuerWert(Struktur.SourceFileNameWithoutExt));
         }
      }

      internal static void PutNewPath(Struktur Struktur, string HauptPfad, string SubFolderFromIni)
      {
         // das muss man noch aufteilen
         // - tbPath
         // - Arbeitsbereich
         // - tbPath & Unterordner aus ini
         // - Arbeitsbereich & Unterordner aus ini
         // - Relative Ordnerstruktur behalten (nur bei NeuerPfad und nicht bei 'Arbeitsbereich' weil wir uns da normal schon im neuen Projekt befinden und kein Bezug mehr zum alten Arbeitsbereich hergestellt werden kann)

         // Select Case Struktur.DocumentTypEnum
         // Case Struktur.DocumentTypeEnum.kBaugruppe, Struktur.DocumentTypeEnum.kSchweissBaugruppe
         //if (string.IsNullOrEmpty(SubFolderFromIni))
         Struktur.CopyBasePath = HauptPfad;
         //else
         //   Struktur.CopyPath = System.IO.Path.Combine(HauptPfad, SubFolderFromIni);
         Struktur.SubPfadVonIni = SubFolderFromIni;


         // Case Struktur.DocumentTypeEnum.kBauteil, Struktur.DocumentTypeEnum.kBlech
         // If UseSubFolderFromIni Then
         // Struktur.CopyPath = IO.Path.Combine(HauptPfad, Settings.PfadBauTeil)
         // Else
         // Struktur.CopyPath = HauptPfad
         // End If

         // Case Struktur.DocumentTypeEnum.kCCTeil
         // If UseSubFolderFromIni Then
         // Struktur.CopyPath = IO.Path.Combine(HauptPfad, Settings.PfadCC)
         // Else
         // Struktur.CopyPath = HauptPfad
         // End If

         // Case Struktur.DocumentTypeEnum.kBibliothek
         // If UseSubFolderFromIni Then
         // Struktur.CopyPath = IO.Path.Combine(HauptPfad, Settings.PfadBibliothek)
         // Else
         // Struktur.CopyPath = HauptPfad
         // End If

         // End Select

         // SubPfad aus TreeView noch anhängen -> wird dynamisch gemacht, jenachdem ob in der Zelle was steht oder nicht
         //if (!string.IsNullOrEmpty(Struktur.SubPfad))
         //   Struktur.CopyPath = System.IO.Path.Combine(Struktur.CopyPath, Struktur.SubPfad);
      }

      internal void PutCounterStartValueFromExtern(string ID, string startValue)
      {
         if (!string.IsNullOrEmpty(startValue))
         {
            Zähler result = null;
            foreach (Zähler c in mCounters)
            {
               if (c.Id == ID && !(c.Trigger == Zähler.TriggerEnum.kNone))
               {
                  result = c;
                  break;
               }
            }
            result?.SetNeuerStartWert(Convert.ToInt32(startValue));
         }
      }
   }

   internal class Name : IEquatable<Name>
   {
      internal string Id = string.Empty;
      internal string Muster = string.Empty;
      private int Start = 0;     // der Start ist 0-basiert
      private int Stellen = 0;   // gesamte Länge 0=alles

      internal Name(string Ausdruck)
      {
         Muster = Ausdruck;

         string nameMuster = @"N(?<start>\d*)?,?(?<stellen>[\d*-]*)?"; // "N(?<start>\d*)(,?(?<stellen>[\d*-]))*" '"N(?<start>\d*),?(?<stellen>[\d*-])" ' pattern ohne ID
                                                                       // http://regexstorm.net/tester?p=N%28%3f%3cstart%3e%5cd*%29%3f%2c%3f%28%3f%3cstellen%3e%5b%5cd*-%5d*%29%3f&i=%5bN0%2c10%5d&o=cs
                                                                       // [N3,6]
         MatchCollection nameMatch = new Regex(nameMuster, RegexOptions.CultureInvariant).Matches(Ausdruck);

         if (nameMatch.Count > 0)
         {
            if (nameMatch[0].Success)
            {
               Debug.WriteLine("  nameMatch  Muster: " + Ausdruck);                                // [N3,6]
               Debug.WriteLine("  nameMatch   start: " + nameMatch[0].Groups["start"].ToString());   // 3
               Debug.WriteLine("  nameMatch stellen: " + nameMatch[0].Groups["stellen"].ToString()); // 6

               // Start
               string tempStart = nameMatch[0].Groups["start"].ToString();
               if (!string.IsNullOrEmpty(tempStart))
                  Start = int.Parse(tempStart);

               // Stellen
               string tempStellen = nameMatch[0].Groups["stellen"].ToString();  // kann eine Zahl oder '-' oder "" sein
               if (Information.IsNumeric(tempStellen))
                  Stellen = int.Parse(tempStellen);
               else if (tempStellen == "-")
                  Stellen = 0;     // bei [N3-] Start = 3, Stellen = alle
               else if (tempStellen == "" & !string.IsNullOrEmpty(tempStart))
                  Stellen = -1;// bei [N3] Start = 3, Stellen = -1
            }
         }
      }

      internal string NeuerWert(String OldString)
      {
         int length = OldString.Length - Start;

         if (Stellen > 0)
            length = Stellen;
         else if (Stellen < 0)
            length = 1;

         string retVal = OldString.Substring(Start, length);
         return retVal;
      }

      bool IEquatable<Name>.Equals(Name other)
      {
         // brauchts für Compare
         if (this.Muster == other.Muster)
            return true;
         else
            return false;
         throw new NotImplementedException();
      }
   }

   internal class Zähler : IEquatable<Zähler>
   {
      internal string Id = string.Empty;
      internal string Muster = string.Empty;
      private int Start = 0;
      private int Schritt = 1;
      private int mWert = 0;

      internal event TickedEventHandler Ticked;  // brauchts für ungetriggerte Zähler die von außen gesteuert werden müssen (über ID)

      internal delegate void TickedEventHandler(Zähler z);

      internal enum TriggerEnum : int
      {
         kNone,
         kIam,
         kIpt
      }

      internal Zähler(string Ausdruck, TriggerEnum trigger) // trigger wird nicht verwendet
      {
         Muster = Ausdruck;

         // 08.11.2022 Trigger wird jetzt von extern gesetzt, jenachdem in welcher Zeile das Muster steht -> klappt leider nicht weil Der Counter vom iam ja auch in der Zeile von ipt vorkommen kann

         // [<C1>0+1:3|iam<C5>] mit ID und resetID von dem der Zähler zurückgesetzt wird 
         // Dim zählerMuster As String = "(?<id><C\d*>)*(?<start>\d*)\+(?<schritt>\d*):(?<stellen>\d*)\|(?<trigger>iam|ipt)" ' pattern für mit und ohne ID
         // Dim zählerMuster As String = "(?<id>(<C\d*>)|C)+(?<start>\d*)?\+?(?<schritt>\d*)?:?(?<stellen>\d*)?\|?(?<trigger>iam|ipt)?" '"(?<id><?C\d*>?)+(?<start>\d*)?\+?(?<schritt>\d*)?:?(?<stellen>\d*)?\|?(?<trigger>iam|ipt)?" '"(?<id><C\d*>)?(?<start>\d*)?\+?(?<schritt>\d*)?:?(?<stellen>\d*)?\|?(?<trigger>iam|ipt)?" ' findet auch die ID separat
         // http://regexstorm.net/tester?p=%28%3f%3cid%3e%28%3cC%5cd*%3e%29%7cC%29%2b%28%3f%3cstart%3e%5cd*%29%3f%5c%2b%3f%28%3f%3cschritt%3e%5cd*%29%3f%3a%3f%28%3f%3cstellen%3e%5cd*%29%3f%5c%7c%3f%28%3f%3ctrigger%3eiam%7cipt%29%3f&i=%5b%3cC2%3e6%2b2%3a1%7ciam%5d+&o=cs
         // "(?<start>\d*)\+(?<schritt>\d*):(?<stellen>\d*)\|(?<trigger>iam|ipt)"
         string zählerMuster = @"(?<id>(<C\d*>)|C)+(?<start>\d*)?\+?(?<schritt>\d*)?:?(?<stellen>\d*)?\|?(?<trigger>iam|ipt)?(?<reset><C\d*>)?"; // mit Reset
                                                                                                                                                 // http://regexstorm.net/tester?p=%28%3f%3cid%3e%28%3cC%5cd*%3e%29%7cC%29%2b%28%3f%3cstart%3e%5cd*%29%3f%5c%2b%3f%28%3f%3cschritt%3e%5cd*%29%3f%3a%3f%28%3f%3cstellen%3e%5cd*%29%3f%5c%7c%3f%28%3f%3ctrigger%3eiam%7cipt%29%3f%28%3f%3creset%3e%3cC%5cd*%3e%29%3f&i=%5b%3cC2%3e6%2b2%3a1%7ciam%3cC5%3e%5d+&o=cs
         MatchCollection counterMatch = new Regex(zählerMuster, RegexOptions.CultureInvariant).Matches(Ausdruck);

         if (counterMatch.Count > 0)
         {
            if (counterMatch[0].Success)
            {
               Debug.WriteLine("  zählerMatch  Muster: " + Ausdruck); // counterMatch(0).Value)           ' [<C1>0+1:3|iam<C5>]
               Debug.WriteLine("  zählerMatch      id: " + counterMatch[0].Groups["id"].ToString());      // <C1>  noch eckige Klammern hinzufügen
               Debug.WriteLine("  zählerMatch   start: " + counterMatch[0].Groups["start"].ToString());   // 0
               Debug.WriteLine("  zählerMatch schritt: " + counterMatch[0].Groups["schritt"].ToString()); // 1         
               Debug.WriteLine("  zählerMatch stellen: " + counterMatch[0].Groups["stellen"].ToString()); // 3
               Debug.WriteLine("  zählerMatch trigger: " + counterMatch[0].Groups["trigger"].ToString()); // iam
               Debug.WriteLine("  zählerMatch   reset: " + counterMatch[0].Groups["reset"].ToString());   // <C5>

               string tempString = string.Empty;

               // ID
               tempString = counterMatch[0].Groups["id"].ToString();
               if (!string.IsNullOrEmpty(tempString))
                  Id = "[" + tempString + "]";
               tempString = string.Empty;

               // Start
               tempString = counterMatch[0].Groups["start"].ToString();
               if (!string.IsNullOrEmpty(tempString))
                  Start = int.Parse(tempString);
               tempString = string.Empty;

               // Schritt
               tempString = counterMatch[0].Groups["schritt"].ToString();
               if (!string.IsNullOrEmpty(tempString))
                  Schritt = int.Parse(tempString);
               tempString = string.Empty;

               // Stellen
               tempString = counterMatch[0].Groups["stellen"].ToString();
               if (!string.IsNullOrEmpty(tempString))
                  Stellen = int.Parse(tempString);
               tempString = string.Empty;

               // Trigger
               // 08.11.2022 Trigger wird jetzt von extern gesetzt, jenachdem in welcher Zeile das Muster steht -> klappt leider nicht weil Der Counter vom iam ja auch in der Zeile von ipt vorkommen kann
               tempString = counterMatch[0].Groups["trigger"].ToString();
               if (tempString == "iam")
                  Trigger = TriggerEnum.kIam;
               else if (tempString == "ipt")
                  Trigger = TriggerEnum.kIpt;

               //Trigger = trigger;  // trigger kommt von extern
               tempString = string.Empty;

               // resetID
               tempString = counterMatch[0].Groups["reset"].ToString();
               if (!string.IsNullOrEmpty(tempString))
                  ResetID = tempString;
               tempString = string.Empty;

               mWert = Start;
            }
         }
      }

      internal void Reset()
      {
         // setzt den Zähler auf StartWert zurück
         mWert = Start;
      }

      internal void Tick()
      {
         // setzt den Zähler eine Schrittweite vor
         Debug.WriteLine("Zähler.Tick Before: " + Id + " Wert: " + Wert);
         Ticked?.Invoke(this);  // brauchts für ungetriggerte Zähler die von außen gesteuert werden müssen (über ID), schickt noch den alten Wert raus bevor getriggert wird
         mWert += Schritt;
         Debug.WriteLine("Zähler.Tick  After: " + Id + " Wert: " + Wert);
      }

      internal void SetNeuerWert(int NeuerWert)
      {
         // brauchts für ungetriggerte Zähler die von außen gesteuert werden müssen (über ID)
         mWert = NeuerWert;
      }

      internal void SetNeuerStartWert(int NeuerStartWert)
      {
         // brauchts für Zähler die von außen gesteuert werden mit TextBox StartWert
         Start = NeuerStartWert;
         Reset();
      }


      internal void SetNeueStellen(int NeueStellen)
      {
         // brauchts für ungetriggerte Zähler die von außen gesteuert werden müssen (über ID)
         Stellen = NeueStellen;
      }

      bool IEquatable<Zähler>.Equals(Zähler other)
      {
         // brauchts für Compare wird aber nicht benutzt
         if (this.Muster == other.Muster)
            return true;
         else
            return false;
         throw new NotImplementedException();
      }

      internal string Wert
      {
         // Wert als formartierten String ausgeben
         // https://www.vb-paradise.de/index.php/Thread/92583-String-mit-Zeichen-beliebig-oft-f%C3%BCllen/
         // evt noch prüfen ob der mWert größer als die Anzahl der Stellen ist und Warnung ausgeben
         //return mWert.ToString(new string("0", Stellen)); // geht nur in VB so
         get
         {
            //string stellenPattern = "";
            //for (int i = 0; i < Stellen; i++)
            //   stellenPattern += "0";
            //return mWert.ToString(stellenPattern);
            return mWert.ToString(new string('0', Stellen));  // mit char '0' müsste es in C# gehen
         }
      }

      internal int Stellen { get; private set; } = 2;

      internal TriggerEnum Trigger { get; } = TriggerEnum.kNone;

      internal string ResetID { get; } = ""; // der Reset wird von außen gesteuert über TickedEvent
   }

   internal class MusterDefinition : IEquatable<MusterDefinition>
   {
      internal MusterDefinition(string name, string musterAsm, string musterPart)
      {
         Name = name;
         MusterAsm = musterAsm;
         MusterPart = musterPart;
      }

      internal string Name { get; private set; }
      internal string MusterAsm { get; private set; }
      internal string MusterPart { get; private set; }

      bool IEquatable<MusterDefinition>.Equals(MusterDefinition other)
      {
         if (this.Name == other.Name)  // evt auch mit Equals()
            return true;
         else
            return false;
         throw new NotImplementedException();
      }
   }
}
