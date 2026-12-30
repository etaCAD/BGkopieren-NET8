using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Inventor;
using Utilities;

namespace BGkopierenCtest
{
    public static class Globals
    {
        public const String PRODUCER = "etaCAD";
        public const String NSPACE = "BGkopierenC";
        public static Boolean ADDINMODE = false;
        public const String INIFILENAME = "BGkopieren.ini";
        public static String INIPATH;

        public static Inventor.Application InventorApplication;
        public static IniFileManager iniMgr;




    }
}
