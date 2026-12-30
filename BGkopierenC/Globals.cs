using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Inventor;
using Utilities;
using System.Diagnostics;

namespace BGkopierenC
{
   public static class Globals
   {
      public static string PRODUCER; //= "etaCAD";
      public static string NSPACE; //= "BGkopierenC";
      public static bool ADDINMODE; // = false;
      public static string INIFILENAME; // = "BGkopieren.ini";
      public static string INIPATH;

      public static Inventor.Application InventorApplication;
      public static IniFileManager iniMgr;
      public static bool OPENVISIBLE = false; 
   }

   public static class Initialization
   {
      public static void SetInventorApplication(Inventor.Application value)
      {
         //AddinGlobal.InventorApplication = value;
         Globals.InventorApplication = value;
      }

      public static void SetProducer(string value)
      {
         //AddinGlobal.PRODUCER = value;
         Globals.PRODUCER = value;
      }

      public static void SetNSpace(string value)
      {
         //AddinGlobal.NSPACE = value;
         Globals.NSPACE = value;
         //AddinGlobal.REGAPPLICATION = value;
      }

      public static void SetAddinMode(bool value)
      {
         Globals.ADDINMODE = value;
      }

      public static void SetOpenVisible(bool value)
      {
         Globals.OPENVISIBLE = value;
      }

      public static void SetIniPath(string value)
      {
         //AddinGlobal.INIPATH = value;
         Globals.INIPATH = value;

         //AddinGlobal.INIFILENAME = System.IO.Path.GetFileName(value);

         try
         {
            //AddinGlobal.iniMgr = new IniFileManager(Globals.INIPATH, IniFileManager.SpracheEnum.deutsch, false);
            //Globals.iniMgr = AddinGlobal.iniMgr;
            Globals.iniMgr = new IniFileManager(Globals.INIPATH, IniFileManager.SpracheEnum.deutsch, false);
         }
         catch (Exception ex)
         {
            Debug.WriteLine("Fehler Utilities BGkopierenC Activate iniMgr: " + ex.Message);
         }
      }
   }
}