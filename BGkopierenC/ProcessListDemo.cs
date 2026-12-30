using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using BGkopierenC.ProcessListDemo;


/* Quelle:
 * Klasse zur Auflistung aller sichtbaren und unsichtbaren Fenster mittels WinAPI weils übers NET mit den ExplorerFenstern nicht klappt.
 * Damit kann man die ganzen Handels auflisten und mit SendMessage das ExplorerFenster auch wieder schließen
 * 
 * https://blog.bigbasti.com/c-alle-sichtbaren-prozesse-fenster-auflisten/
 * 
 * https://www.c-plusplus.net/forum/topic/347600/c-bestimmtes-explorer-fenster-schlie%C3%9Fen/5
 * 
 * 
 */

namespace BGkopierenC
{
   namespace ProcessListDemo
   {
      public class Window
      {
         public string winTitle { get; set; }        //Titel des Fensters
         public IntPtr winHandle { get; set; }       //Das Handle des Fensters
         public bool winVisible { get; set; }        //Gibt an, ob das Fenster sichtbar ist
         public Declarations.Point winSize { get; set; } //Größe des Fenster
         public Declarations.Point winPos { get; set; }  //Position des Fensters
         public string winClass { get; set; }        //Klasse des Fensters
         public WinType winType { get; set; }        //Bitte ignorieren, spielt für die Demo keine Rolle

         /// <summary>
         /// Gibt an, Welcher Art das Fenster ist da je nach Typ verschiedene Regeln gelten
         /// </summary>
         public enum WinType
         {
            Normal = 0,
            Explorer = 1
         }

         /// <summary>
         /// Erstellt eine neue Instanz der Klasse mit den angegebenen Paramrtern
         /// </summary>
         /// <param name="title">Der Titel des Fensters</param>
         /// <param name="handle">Das Fensterhandle des Fensters</param>
         /// <param name="classe">Die Klasse/Art des Fensters</param>
         /// <param name="isVisible">True wenn der Fenster minimiert ist</param>
         /// <param name="pos">Die Position des Fensters auf dem Bildschirm</param>
         /// <param name="size">Die Größe des Fensters</param>
         public Window(string title, IntPtr handle, string classe, bool isVisible,
             Declarations.Point pos, Declarations.Point size, WinType type)
         {
            this.winTitle = title;
            this.winHandle = handle;
            this.winClass = classe;
            this.winVisible = isVisible;
            this.winPos = pos;
            this.winSize = size;
            this.winType = type;
         }
      }
   }
   public class Windows
   {
      /// <summary>
      /// Beinhaltet alle zur Zeit geöffneten und Minimierten Fenster
      /// </summary>
      public LinkedList<Window> lstWindows { get ; set; }

      /// <summary>
      /// Erstellt eine neue Windows-Klasse und ließt die Informationen
      /// über alle verfügbaren Fenster aus
      /// </summary>
      public Windows()
      {
         lstWindows = new LinkedList<Window>();

         getWindows();
      }

      /// <summary>
      /// Delegate Funktion für EnumWindows (Siehe Declarations)
      /// Gibt die Werte an EnumWindowCallBack weiter
      /// </summary>
      /// <param name="hwnd">Fensterhandle</param>
      /// <param name="lParam">Nicht benutzt bitte 0 angeben</param>
      /// <returns>Bei Erfolg True</returns>
      public delegate bool WinCallBack(int hwnd, int lParam);

      public void getWindows()
      {
         lstWindows.Clear();

         //Liste mit Fenstern befüllen
         Declarations.EnumWindows(new WinCallBack(EnumWindowCallBack), 0);

      }

      /// <summary>
      /// Gibt die Anzahl gefundener Fenster zurück
      /// </summary>
      /// <returns>Integer mit der Anahl der Fenster</returns>
      public int winCount()
      {
         return lstWindows.Count();
      }

      public int winCountVisible()
      {
         return lstWindows.Where(w => w.winVisible == true).ToList().Count();
      }

      /// <summary>
      /// Diese Funktion wird durch die Delegate Funktion WinCallBack aufgerufen
      /// und iteriert durch alle zur Zeit geöffneten Fenster
      /// </summary>
      /// <param name="hwnd">Erhält den Fensterhandle</param>
      /// <param name="lParam">Diese Variable ist ungenutzt!</param>
      /// <returns>Bei Erfolg gibt diese Funktion True zurück</returns>
      private bool EnumWindowCallBack(int hwnd, int lParam)
      {
         IntPtr windowHandle = (IntPtr)hwnd;

         StringBuilder sb = new StringBuilder(1024);
         StringBuilder sbc = new StringBuilder(256);

         Declarations.GetClassName(hwnd, sbc, sbc.Capacity);
         Declarations.GetWindowText((int)windowHandle, sb, sb.Capacity);

         //Nur Prozesse mit einer Beschreibung, also einem Fenster bearbeiten
         if (sb.Length > 0)
         {
            Declarations.RECT r = new Declarations.RECT(); //Fensterposition & Größe bestimmen:
            Declarations.GetWindowRect(windowHandle, ref r);


            Window w = new Window(sb + "",
                                    windowHandle,
                                    sbc + "",
                                    Declarations.IsWindowVisible(windowHandle),
                                    new Declarations.Point(r.Left, r.Top),
                                    new Declarations.Point(r.Right - r.Left, r.Bottom - r.Top),
                                    Window.WinType.Normal);
            this.lstWindows.AddLast(w);
         }
         return true;
      }
   }

   public class Declarations
   {
      [DllImport("user32.dll")] //Die Position und Größe eines Fensters bestimmen
      public static extern long GetWindowRect(IntPtr hwnd, ref RECT lpRect);

      [DllImport("user32.dll")] //Prüfen, ob ein Fenster Sichtbar ist
      public static extern bool IsWindowVisible(IntPtr hWnd);

      [DllImport("user32.Dll")] //Alle offenen Fenster abrufen
      public static extern int EnumWindows(Windows.WinCallBack x, int y);

      [DllImport("User32.Dll")] //Titel eines Fensters auslesen
      public static extern void GetWindowText(int h, StringBuilder s, int nMaxCount);

      [DllImport("User32.Dll")] //Die Klasse des Fensters besimmen
      public static extern void GetClassName(int h, StringBuilder s, int nMaxCount);

      [DllImport("user32.dll", CharSet = CharSet.Auto)]  // Fenster schließen: https://www.c-plusplus.net/forum/topic/347600/c-bestimmtes-explorer-fenster-schlie%C3%9Fen/5
      public static extern IntPtr SendMessage(IntPtr hWnd, UInt32 Msg, IntPtr wParam, IntPtr lParam);

      public static UInt32 WM_CLOSE = 0x0010;

      [StructLayout(LayoutKind.Sequential)]
      public struct RECT
      {
         public int Left;
         public int Top;
         public int Right;
         public int Bottom;
      }

      public struct Point
      {
         public int x;
         public int y;

         public Point(int x, int y)
         {
            this.x = x;
            this.y = y;
         }
      }
   }

}
