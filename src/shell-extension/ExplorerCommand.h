#pragma once

#include <windows.h>
#include <shobjidl.h>
#include <string>
#include <vector>

// CLSID definitions (must match package/AppxManifest.xml)
extern "C" const GUID CLSID_VeqloQuickCommand;
extern "C" const GUID CLSID_VeqloQuickConvertCommand;
extern "C" const GUID CLSID_VeqloQuickCompressCommand;
extern "C" const GUID CLSID_VeqloQuickResizeCommand;
extern "C" const GUID CLSID_VeqloQuickInspectCommand;

// One command class for the parent entry and all four subcommands.
// The parent has an empty verb and enumerates the subcommands; each
// subcommand launches VeqloQuick.exe with its verb and the selected files.
class VeqloQuickCommand : public IExplorerCommand
{
public:
    VeqloQuickCommand(const GUID& clsid, const wchar_t* title,
                      const wchar_t* toolTip, const wchar_t* verb);
    virtual ~VeqloQuickCommand();

    // IUnknown
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;

    // IExplorerCommand
    IFACEMETHODIMP GetTitle(IShellItemArray* psiItemArray, LPWSTR* ppszName) override;
    IFACEMETHODIMP GetIcon(IShellItemArray* psiItemArray, LPWSTR* ppszIcon) override;
    IFACEMETHODIMP GetToolTip(IShellItemArray* psiItemArray, LPWSTR* ppszInfoTip) override;
    IFACEMETHODIMP GetCanonicalName(GUID* pguidCommandName) override;
    IFACEMETHODIMP GetState(IShellItemArray* psiItemArray, BOOL fOkToBeSlow, EXPCMDSTATE* pCmdState) override;
    IFACEMETHODIMP Invoke(IShellItemArray* psiItemArray, IBindCtx* pbc) override;
    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* pFlags) override;
    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** ppEnum) override;

private:
    long m_refCount;
    GUID m_clsid;
    std::wstring m_title;
    std::wstring m_toolTip;
    std::wstring m_verb; // empty for the parent entry

    bool IsParent() const { return m_verb.empty(); }
};

// Sub-commands enumerator
class VeqloQuickEnumCommands : public IEnumExplorerCommand
{
public:
    VeqloQuickEnumCommands();
    virtual ~VeqloQuickEnumCommands();

    // IUnknown
    IFACEMETHODIMP QueryInterface(REFIID riid, void** ppv) override;
    IFACEMETHODIMP_(ULONG) AddRef() override;
    IFACEMETHODIMP_(ULONG) Release() override;

    // IEnumExplorerCommand
    IFACEMETHODIMP Next(ULONG celt, IExplorerCommand** pUICommand, ULONG* pceltFetched) override;
    IFACEMETHODIMP Skip(ULONG celt) override;
    IFACEMETHODIMP Reset() override;
    IFACEMETHODIMP Clone(IEnumExplorerCommand** ppEnum) override;

private:
    long m_refCount;
    std::vector<IExplorerCommand*> m_commands;
    size_t m_currentIndex;
};

// Creates the command object for a CLSID, or nullptr if unknown.
IExplorerCommand* CreateVeqloQuickCommand(REFCLSID rclsid);
