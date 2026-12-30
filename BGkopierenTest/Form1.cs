// https://www.virtual-maxim.de/visual-studio-quellcode-automatisch-formatieren/
// Strg + D 
// Bearbeiten->Erweiert->Dokument formatieren 

using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Inventor;
using System.Runtime.InteropServices;
using System.Diagnostics;
//using Utilities;

namespace BGkopierenCtest
{
   public partial class Form1 : Form
   {

      private Document mActiveDocument;

      public Form1()
      {
         InitializeComponent();
      }

      private void Form1_Load(object sender, EventArgs e)
      {
         try
         {
            Globals.InventorApplication = (Inventor.Application)etaCAD.Marshal2.GetActiveObject("Inventor.Application");

            // Einstellungen in PublicDocuments
            Globals.INIPATH = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.CommonDocuments), Globals.PRODUCER, Globals.NSPACE, Globals.INIFILENAME);

            // Für Debug Einstellungen in bin/Debug
            string asmPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string path = System.IO.Path.GetDirectoryName(asmPath);
            Globals.INIPATH = System.IO.Path.Combine(path, Globals.INIFILENAME); //System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) Globals.INIFILENAME);
            Debug.WriteLine("Globals.INIPATH: " + Globals.INIPATH);
            Globals.iniMgr = new Utilities.IniFileManager(Globals.INIPATH, Utilities.IniFileManager.SpracheEnum.deutsch, false);

            //mActiveDocument = Globals.InventorApplication.ActiveDocument;

            Utilities.Initialization.SetInventorApplication(Globals.InventorApplication);
            Utilities.Initialization.SetProducer(Globals.PRODUCER);
            Utilities.Initialization.SetNSpace(Globals.NSPACE);
            Utilities.Initialization.SetIniPath(Globals.INIPATH);

            BGkopierenC.Initialization.SetInventorApplication(Globals.InventorApplication);
            BGkopierenC.Initialization.SetProducer(Globals.PRODUCER);
            BGkopierenC.Initialization.SetNSpace(Globals.NSPACE);
            BGkopierenC.Initialization.SetIniPath(Globals.INIPATH);
         }

         catch (Exception ex)
         {
            MessageBox.Show("Start Inventor " + ex.Message);
         }
      }

      private void button1_Click(object sender, EventArgs e)
      {
         try
         {
            mActiveDocument = Globals.InventorApplication.ActiveDocument;

            if (mActiveDocument != null)
            {
               if (mActiveDocument.DocumentType == DocumentTypeEnum.kAssemblyDocumentObject)
               {
                  List<string> selection = new List<string>();
                  if (mActiveDocument.SelectSet.Count > 0)
                  {
                     foreach (object sel in mActiveDocument.SelectSet)
                     {
                        Document doc = null;
                        if (sel is ComponentOccurrence occ) doc = (Inventor.Document)occ.Definition.Document;
                        else if (sel is WeldmentComponentDefinition wDef) doc = (Inventor.Document)wDef.Document;
                        else if (sel is AssemblyComponentDefinition aDef) doc = (Inventor.Document)aDef.Document;
                        else if (sel is PartComponentDefinition pDef) doc = (Inventor.Document)pDef.Document;
                        // add doc to selection
                        if (doc != null && !selection.Contains(doc.FullFileName)) selection.Add(doc.FullFileName);
                     }
                  }

                  Debug.WriteLine("BGkopieren Selection: " + selection.Count.ToString());


                  BGkopierenC.frmBGKopierenC bgCopy = new BGkopierenC.frmBGKopierenC((AssemblyDocument)mActiveDocument, selection);
                  bgCopy.Show();
               }
            }


         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler BGkopieren.Start: " + ex.Message);
         }
      }
   }
}
