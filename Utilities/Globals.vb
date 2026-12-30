Imports System.Collections.Generic
Imports System.Runtime.InteropServices

Imports Inventor


'Friend Class AddinGlobal

'   Public Shared PRODUCER As String '= "Bottero Tools"           ' für msgboxen
'   Public Shared NSPACE As String ' = "BotteroTools"              ' NameSpace für icons
'   Public Shared REGAPPLICATION As String '= "BotteroTools"      ' for Registry 
'   'Public Const TESTBETRIEB As Boolean = False                 ' for iPropEditor Testing
'   Public Shared INIFILENAME As String = "BotteroTools.ini"

'   Public Shared ADDINMODE As Boolean = True

'   Public Shared InventorApplication As Inventor.Application

'   'Public Shared TargetVersions() As Integer = New Integer() {2017} ' defines the designated Inventor version

'   'Public Shared CmdCategory As Inventor.CommandCategory

'   Public Shared iniMgr As IniFileManager ' stellt den globalen Zugang zur ini her und aktualisiert bei Änderungen
'   Public Shared INIPATH As String

'End Class


Friend Class Globals

   Public Shared PRODUCER As String '= AddinGlobal.PRODUCER       ' für msgboxen
   Public Shared NSPACE As String = "Utilities" ' sonst klappts mit den Icons nicht
   'Public Shared INIFILENAME As String = AddinGlobal.INIFILENAME

   Public Shared InventorApplication As Inventor.Application

   Public Shared iniMgr As IniFileManager
   Public Shared INIPATH As String

   Public Shared ADDINMODE As Boolean = True

End Class


Public Class Initialization

   Public Shared Sub SetInventorApplication(ByVal value As Inventor.Application)
      'AddinGlobal.InventorApplication = value
      Globals.InventorApplication = value
   End Sub

   Public Shared Sub SetProducer(ByVal value As String)
      'AddinGlobal.PRODUCER = value
      Globals.PRODUCER = value
   End Sub

   Public Shared Sub SetNSpace(ByVal value As String)
      'AddinGlobal.NSPACE = value
      'Globals.NSPACE = value
      'AddinGlobal.REGAPPLICATION = value
   End Sub

   Public Shared Sub SetIniPath(ByVal value As String)
      'AddinGlobal.INIPATH = value
      Globals.INIPATH = value

      'AddinGlobal.INIFILENAME = System.IO.Path.GetFileName(value)

      Try
         'AddinGlobal.iniMgr = New IniFileManager(Globals.INIPATH, IniFileManager.SpracheEnum.deutsch, False)
         Globals.iniMgr = New IniFileManager(Globals.INIPATH, IniFileManager.SpracheEnum.deutsch, False) 'AddinGlobal.iniMgr
      Catch ex As Exception
         Debug.WriteLine("Fehler Utilities Activate iniMgr: " & ex.Message)
      End Try

   End Sub

End Class

