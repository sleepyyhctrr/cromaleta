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
SetCompressor /SOLID lzma
!define MUI_ICON "Brand.ico"
!define MUI_UNICON "Brand.ico"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Cromaleta"
!define CTX "Software\Classes\Directory\shell\Cromaleta"
!define CTXQUICK "Software\Classes\Directory\shell\CromaletaQuick"
!define CTXNEW "Software\Classes\Directory\Background\shell\CromaletaNew"
!define APPMUTEX "Local\Cromaleta.App"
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
LangString Replace ${LANG_ENGLISH} "Cromaleta is already installed. Replace it with ${APP_VERSION}? Your library, history and folder icons are kept."
LangString Replace ${LANG_SPANISH} "Cromaleta ya está instalado. ¿Sustituirlo por la ${APP_VERSION}? Se conservan tu biblioteca, el historial y los iconos de tus carpetas."
LangString AppRunning ${LANG_ENGLISH} "Cromaleta is running. Close it and try again. Nothing was changed."
LangString AppRunning ${LANG_SPANISH} "Cromaleta está abierto. Ciérralo e inténtalo de nuevo. No se cambió nada."
LangString RemoveFailed ${LANG_ENGLISH} "The installed copy could not remove its updates. Nothing was uninstalled."
LangString RemoveFailed ${LANG_SPANISH} "La copia instalada no pudo retirar sus actualizaciones. No se desinstaló nada."
Var isolated
Var remnant
Var replace

; Neither the installer nor the uninstaller may change files under a running app: both
; would leave a half-updated installation. Abort before touching anything (error 4).
!macro RequireAppClosed WHAT
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, t "${APPMUTEX}") p .R1'
  ${If} $R1 != 0
    System::Call 'kernel32::CloseHandle(p R1)'
    ${IfNot} ${Silent}
      MessageBox MB_OK|MB_ICONSTOP "$(AppRunning)" /SD IDOK
    ${EndIf}
    SetErrorLevel 4
    Abort
  ${EndIf}
!macroend

Function .onInit
  SetShellVarContext current
  SetRegView 64
  !insertmacro RequireAppClosed installer
  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/ISOLATED" $R1
  IfErrors normal
    StrCpy $isolated "yes"
    Goto check
  normal:
    StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Cromaleta"
    ReadRegStr $R0 HKCU "${UNKEY}" "UninstallString"
    StrCmp $R0 "" unregistered
    ; A registration without its uninstaller means the folder was deleted by hand.
    ; Asking to uninstall first would leave no way to install again.
    IfFileExists "$INSTDIR\Uninstall.exe" exists
    unregistered:
    ; No usable registration: these are remains of an interrupted uninstall, and
    ; reinstalling over them is safe. The user's data folders are not in the payload.
    ; A portable copy placed here keeps its own data and is never overwritten.
    IfFileExists "$INSTDIR\portable.flag" exists
    StrCpy $remnant "yes"
  check:
  IfFileExists "$INSTDIR\*.*" 0 clean
    StrCmp $remnant "yes" done 0
    Goto exists
  clean:
  done:
  Return
  exists:
  ; Only an installation of ours has all three. Anything else in the way is respected.
  ${If} ${FileExists} "$INSTDIR\Uninstall.exe"
  ${AndIf} ${FileExists} "$INSTDIR\Cromaleta.exe"
  ${AndIf} ${FileExists} "$INSTDIR\Cromaleta.runtimeconfig.json"
    MessageBox MB_OKCANCEL|MB_ICONQUESTION "$(Replace)" /SD IDOK IDOK agreed
    SetErrorLevel 1
    Abort
    agreed:
    StrCpy $replace "yes"
    StrCpy $remnant "yes"
    Return
  ${EndIf}
  MessageBox MB_OK|MB_ICONEXCLAMATION "$(NotEmpty)" /SD IDOK
  SetErrorLevel 3
  Abort
FunctionEnd

Section
  ${If} $replace == "yes"
    ; Its own uninstaller knows its files. It runs in place, so that this waits for it, and stops
    ; before deleting anything when the app is open or its updates cannot be removed.
    ClearErrors
    ExecWait '"$INSTDIR\Uninstall.exe" /S _?=$INSTDIR' $R2
    ${If} ${Errors}
    ${OrIf} $R2 != 0
      ${IfNot} ${Silent}
        MessageBox MB_OK|MB_ICONSTOP "$(RemoveFailed)" /SD IDOK
      ${EndIf}
      SetErrorLevel 5
      Abort
    ${EndIf}
  ${EndIf}
  SetOutPath "$INSTDIR"
  ${If} $remnant == "yes"
    SetOverwrite on
  ${Else}
    SetOverwrite off
  ${EndIf}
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

Function un.onInit
  SetShellVarContext current
  SetRegView 64
  !insertmacro RequireAppClosed uninstaller
FunctionEnd

Section "Uninstall"
  SetShellVarContext current
  SetRegView 64
  IfFileExists "$INSTDIR\Cromaleta.runtimeconfig.json" +2
  Abort
  ; Remove the versioned copies first. If the installed app cannot retire them,
  ; abort before deleting anything so the installation stays complete (error 5).
  ${If} ${FileExists} "$INSTDIR\Cromaleta.exe"
    ClearErrors
    ExecWait '"$INSTDIR\Cromaleta.exe" --remove-updates' $R1
    ${If} ${Errors}
    ${OrIf} $R1 != 0
      ${IfNot} ${Silent}
        MessageBox MB_OK|MB_ICONSTOP "$(RemoveFailed)" /SD IDOK
      ${EndIf}
      SetErrorLevel 5
      Abort
    ${EndIf}
  ${EndIf}
  ReadRegStr $R0 HKCU "${UNKEY}" "DisplayIcon"
  StrCmp $R0 "$INSTDIR\Cromaleta.exe" 0 files
    DeleteRegKey HKCU "${UNKEY}"
    Delete "$SMPROGRAMS\Cromaleta.lnk"
    ; Own the whole key: the parent holds values, so a command-only delete would
    ; leave an orphan menu behind. Entries of another installation are respected.
    ReadRegStr $R0 HKCU "${CTX}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" "%1"' 0 quickcheck
      DeleteRegKey HKCU "${CTX}"
    quickcheck:
    ReadRegStr $R0 HKCU "${CTXQUICK}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" --quick "%1"' 0 newcheck
      DeleteRegKey HKCU "${CTXQUICK}"
    newcheck:
    ReadRegStr $R0 HKCU "${CTXNEW}\command" ""
    StrCmp $R0 '"$INSTDIR\Cromaleta.exe" --new "%V"' 0 files
      DeleteRegKey HKCU "${CTXNEW}"
  files:
  !include "remove-files.nsh"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
