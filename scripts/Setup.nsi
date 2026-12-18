Unicode true
RequestExecutionLevel user
!ifndef APP_VERSION
  !define APP_VERSION "1.0.0"
!endif
!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
Name "Cromaleta"
OutFile "Cromaleta-${APP_VERSION}-win-x64-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\Cromaleta"
SetCompressor /SOLID zlib
!define MUI_ICON "Brand.ico"
!define MUI_UNICON "Brand.ico"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Cromaleta"
!define CTX "Software\Classes\Directory\shell\Cromaleta"
!define CTXQUICK "Software\Classes\Directory\shell\CromaletaQuick"
!define CTXNEW "Software\Classes\Directory\Background\shell\CromaletaNew"
VIProductVersion "${APP_VERSION}.0"
VIAddVersionKey "ProductName" "Cromaleta"
VIAddVersionKey "FileDescription" "Cromaleta Setup"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "Cromaleta contributors"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Spanish"

LangString NotEmpty ${LANG_ENGLISH} "The destination already exists. Uninstall the previous version first. Local history will be kept."
LangString NotEmpty ${LANG_SPANISH} "El destino ya existe. Desinstala la versión anterior. Se conservará el historial."
Var isolated

Function .onInit
  SetShellVarContext current
  SetRegView 64
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/ISOLATED" $R1
  IfErrors normal
    StrCpy $isolated "yes"
    Goto check
  normal:
    StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Cromaleta"
    ReadRegStr $R0 HKCU "${UNKEY}" "UninstallString"
    StrCmp $R0 "" +2
    Goto exists
    IfFileExists "$SMPROGRAMS\Cromaleta.lnk" exists
  check:
  IfFileExists "$INSTDIR\*.*" exists
  Return
  exists:
  MessageBox MB_OK|MB_ICONEXCLAMATION "$(NotEmpty)" /SD IDOK
  SetErrorLevel 3
  Abort
FunctionEnd

Section
  SetOutPath "$INSTDIR"
  SetOverwrite off
  File /r "payload\*.*"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  StrCmp $isolated "yes" complete
  CreateShortcut "$SMPROGRAMS\Cromaleta.lnk" "$INSTDIR\Cromaleta.exe"
  WriteRegStr HKCU "${UNKEY}" "DisplayName" "Cromaleta"
  WriteRegStr HKCU "${UNKEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNKEY}" "Publisher" "Cromaleta contributors"
  WriteRegStr HKCU "${UNKEY}" "DisplayIcon" "$INSTDIR\Cromaleta.exe"
  WriteRegStr HKCU "${UNKEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${UNKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNKEY}" "NoRepair" 1
  complete:
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  SetRegView 64
  IfFileExists "$INSTDIR\Cromaleta.runtimeconfig.json" +2
  Abort
  ExecWait '"$INSTDIR\Cromaleta.exe" --remove-updates' $R1
  ReadRegStr $R0 HKCU "${UNKEY}" "DisplayIcon"
  StrCmp $R0 "$INSTDIR\Cromaleta.exe" 0 files
    DeleteRegKey HKCU "${UNKEY}"
    Delete "$SMPROGRAMS\Cromaleta.lnk"
    ReadRegStr $R0 HKCU "${CTX}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" "%1"' 0 quickcheck
      DeleteRegKey HKCU "${CTX}\command"
      DeleteRegKey /ifempty HKCU "${CTX}"
    quickcheck:
    ReadRegStr $R0 HKCU "${CTXQUICK}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" --quick "%1"' 0 newcheck
      DeleteRegKey HKCU "${CTXQUICK}\command"
      DeleteRegKey /ifempty HKCU "${CTXQUICK}"
    newcheck:
    ReadRegStr $R0 HKCU "${CTXNEW}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" --new "%V"' 0 files
      DeleteRegKey HKCU "${CTXNEW}\command"
      DeleteRegKey /ifempty HKCU "${CTXNEW}"
  files:
  !include "remove-files.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
