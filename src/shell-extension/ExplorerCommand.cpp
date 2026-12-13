#include "ExplorerCommand.h"
#include <shlwapi.h>
#include <cwchar>
#include <cstdio>

// GUIDs (must match package/AppxManifest.xml)
// {65863AF6-B22D-4C52-BB0F-610D11268E04}
extern "C" const GUID CLSID_VeqloQuickCommand =
    { 0x65863af6, 0xb22d, 0x4c52, { 0xbb, 0xf, 0x61, 0xd, 0x11, 0x26, 0x8e, 0x4 } };
// {1ADC95E5-04A9-45AD-9CE9-470680AA2E5A}
extern "C" const GUID CLSID_VeqloQuickConvertCommand =
    { 0x1adc95e5, 0x4a9, 0x45ad, { 0x9c, 0xe9, 0x47, 0x6, 0x80, 0xaa, 0x2e, 0x5a } };
// {2BDD86F6-15BA-46BE-ADFA-581791BB3F6B}
extern "C" const GUID CLSID_VeqloQuickCompressCommand =
    { 0x2bdd86f6, 0x15ba, 0x46be, { 0xad, 0xfa, 0x58, 0x17, 0x91, 0xbb, 0x3f, 0x6b } };
// {3CEE9707-26CB-47CF-BE0B-692802CC407C}
extern "C" const GUID CLSID_VeqloQuickResizeCommand =
    { 0x3cee9707, 0x26cb, 0x47cf, { 0xbe, 0xb, 0x69, 0x28, 0x2, 0xcc, 0x40, 0x7c } };
// {4DFF0818-37DC-48DF-BF1C-7A3913DD518D}
extern "C" const GUID CLSID_VeqloQuickInspectCommand =
    { 0x4dff0818, 0x37dc, 0x48df, { 0xbf, 0x1c, 0x7a, 0x39, 0x13, 0xdd, 0x51, 0x8d } };

extern HMODULE g_hModule;
extern long g_serverLocks;

namespace
{

HRESULT DuplicateShellString(const wchar_t* source, LPWSTR* dest)
{
    if (!dest) return E_POINTER;
    *dest = nullptr;
    return SHStrDupW(source, dest);
}

// Directory containing this DLL (and VeqloQuick.exe), without MAX_PATH
// truncation surprises.
std::wstring GetModuleDirectory()
{
    std::vector<wchar_t> buffer(MAX_PATH);
    for (;;)
    {
        DWORD length = GetModuleFileNameW(g_hModule, buffer.data(),
                                          static_cast<DWORD>(buffer.size()));
        if (length == 0) return std::wstring();
        if (length < buffer.size())
        {
            std::wstring path(buffer.data(), length);
            size_t slash = path.find_last_of(L"\\/");
            return slash == std::wstring::npos ? std::wstring() : path.substr(0, slash);
        }
        buffer.resize(buffer.size() * 2);
        if (buffer.size() > 32768) return std::wstring();
    }
}

std::wstring GetExecutablePath()
{
    std::wstring dir = GetModuleDirectory();
    if (dir.empty()) return L"VeqloQuick.exe";
    return dir + L"\\VeqloQuick.exe";
}

// Writes the selected paths (UTF-8, one per line) to a temp file and returns
// its path. Used when the selection is too large for a command line
// (CreateProcess caps it at 32,767 characters). VeqloQuick.exe deletes the
// list file after reading it.
std::wstring WriteInputListFile(const std::vector<std::wstring>& paths)
{
    wchar_t tempDir[MAX_PATH] = { 0 };
    if (GetTempPathW(ARRAYSIZE(tempDir), tempDir) == 0) return std::wstring();

    wchar_t tempFile[MAX_PATH] = { 0 };
    if (GetTempFileNameW(tempDir, L"vql", 0, tempFile) == 0) return std::wstring();

    HANDLE file = CreateFileW(tempFile, GENERIC_WRITE, 0, nullptr,
                              CREATE_ALWAYS, FILE_ATTRIBUTE_TEMPORARY, nullptr);
    if (file == INVALID_HANDLE_VALUE) return std::wstring();

    bool ok = true;
    for (const std::wstring& path : paths)
    {
        int needed = WideCharToMultiByte(CP_UTF8, 0, path.c_str(),
                                         static_cast<int>(path.size()),
                                         nullptr, 0, nullptr, nullptr);
        if (needed <= 0) { ok = false; break; }
        std::vector<char> utf8(static_cast<size_t>(needed) + 2);
        WideCharToMultiByte(CP_UTF8, 0, path.c_str(),
                            static_cast<int>(path.size()),
                            utf8.data(), needed, nullptr, nullptr);
        utf8[needed] = '\r';
        utf8[needed + 1] = '\n';

        DWORD written = 0;
        if (!WriteFile(file, utf8.data(), static_cast<DWORD>(needed + 2),
                       &written, nullptr))
        {
            ok = false;
            break;
        }
    }

    CloseHandle(file);
    if (!ok)
    {
        DeleteFileW(tempFile);
        return std::wstring();
    }
    return std::wstring(tempFile);
}

bool LaunchVeqloQuickAction(const std::wstring& verb, IShellItemArray* psiItemArray)
{
    if (!psiItemArray) return false;

    DWORD itemCount = 0;
    if (FAILED(psiItemArray->GetCount(&itemCount)) || itemCount == 0) return false;

    std::vector<std::wstring> paths;
    for (DWORD i = 0; i < itemCount; i++)
    {
        IShellItem* pItem = nullptr;
        if (SUCCEEDED(psiItemArray->GetItemAt(i, &pItem)) && pItem)
        {
            LPWSTR pszPath = nullptr;
            if (SUCCEEDED(pItem->GetDisplayName(SIGDN_FILESYSPATH, &pszPath)) && pszPath)
            {
                paths.emplace_back(pszPath);
                CoTaskMemFree(pszPath);
            }
            pItem->Release();
        }
    }
    if (paths.empty()) return false;

    std::wstring exePath = GetExecutablePath();
    std::wstring commandLine = L"\"" + exePath + L"\" " + verb;

    // Estimate the full command line; fall back to a list file when needed.
    size_t estimated = commandLine.size();
    for (const std::wstring& path : paths) estimated += path.size() + 12;

    if (estimated < 30000)
    {
        for (const std::wstring& path : paths)
        {
            commandLine += L" --input \"" + path + L"\"";
        }
    }
    else
    {
        std::wstring listFile = WriteInputListFile(paths);
        if (listFile.empty()) return false;
        commandLine += L" --input-list \"" + listFile + L"\"";
    }

    STARTUPINFOW si = { sizeof(si) };
    PROCESS_INFORMATION pi = { 0 };

    std::vector<wchar_t> cmdBuffer(commandLine.begin(), commandLine.end());
    cmdBuffer.push_back(L'\0');

    std::wstring moduleDir = GetModuleDirectory();
    BOOL success = CreateProcessW(
        exePath.c_str(),
        cmdBuffer.data(),
        nullptr,
        nullptr,
        FALSE,
        0,
        nullptr,
        moduleDir.empty() ? nullptr : moduleDir.c_str(),
        &si,
        &pi);

    if (!success) return false;

    CloseHandle(pi.hProcess);
    CloseHandle(pi.hThread);
    return true;
}

struct CommandDefinition
{
    const GUID* Clsid;
    const wchar_t* Title;
    const wchar_t* ToolTip;
    const wchar_t* Verb;
};

const CommandDefinition kCommands[] =
{
    { &CLSID_VeqloQuickCommand, L"Veqlo Quick",
      L"Convert, compress, resize and inspect images", L"" },
    { &CLSID_VeqloQuickConvertCommand, L"Convert",
      L"Convert to JPG, PNG, WebP, GIF, BMP, TIFF or ICO", L"convert" },
    { &CLSID_VeqloQuickCompressCommand, L"Compress",
      L"Make the file smaller without changing dimensions", L"compress" },
    { &CLSID_VeqloQuickResizeCommand, L"Resize",
      L"Change the image dimensions", L"resize" },
    { &CLSID_VeqloQuickInspectCommand, L"Inspect details",
      L"See dimensions, camera data and location, or clean metadata", L"inspect" },
};

} // namespace

IExplorerCommand* CreateVeqloQuickCommand(REFCLSID rclsid)
{
    for (const CommandDefinition& definition : kCommands)
    {
        if (IsEqualCLSID(rclsid, *definition.Clsid))
        {
            return new (std::nothrow) VeqloQuickCommand(
                *definition.Clsid, definition.Title,
                definition.ToolTip, definition.Verb);
        }
    }
    return nullptr;
}

// ---------------------------------------------------------------------------
// VeqloQuickCommand
// ---------------------------------------------------------------------------
VeqloQuickCommand::VeqloQuickCommand(const GUID& clsid, const wchar_t* title,
                                     const wchar_t* toolTip, const wchar_t* verb)
    : m_refCount(1), m_clsid(clsid), m_title(title), m_toolTip(toolTip), m_verb(verb)
{
    InterlockedIncrement(&g_serverLocks);
}

VeqloQuickCommand::~VeqloQuickCommand()
{
    InterlockedDecrement(&g_serverLocks);
}

IFACEMETHODIMP VeqloQuickCommand::QueryInterface(REFIID riid, void** ppv)
{
    if (!ppv) return E_POINTER;
    *ppv = nullptr;

    if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IExplorerCommand))
    {
        *ppv = static_cast<IExplorerCommand*>(this);
        AddRef();
        return S_OK;
    }
    return E_NOINTERFACE;
}

IFACEMETHODIMP_(ULONG) VeqloQuickCommand::AddRef()
{
    return InterlockedIncrement(&m_refCount);
}

IFACEMETHODIMP_(ULONG) VeqloQuickCommand::Release()
{
    ULONG count = InterlockedDecrement(&m_refCount);
    if (count == 0) delete this;
    return count;
}

IFACEMETHODIMP VeqloQuickCommand::GetTitle(IShellItemArray*, LPWSTR* ppszName)
{
    return DuplicateShellString(m_title.c_str(), ppszName);
}

IFACEMETHODIMP VeqloQuickCommand::GetIcon(IShellItemArray*, LPWSTR* ppszIcon)
{
    if (!ppszIcon) return E_POINTER;
    *ppszIcon = nullptr;
    if (!IsParent()) return E_NOTIMPL;

    // The app executable carries the icon resource (built with /win32icon).
    std::wstring iconSpec = L"\"" + GetExecutablePath() + L"\",0";
    return DuplicateShellString(iconSpec.c_str(), ppszIcon);
}

IFACEMETHODIMP VeqloQuickCommand::GetToolTip(IShellItemArray*, LPWSTR* ppszInfoTip)
{
    return DuplicateShellString(m_toolTip.c_str(), ppszInfoTip);
}

IFACEMETHODIMP VeqloQuickCommand::GetCanonicalName(GUID* pguidCommandName)
{
    if (!pguidCommandName) return E_POINTER;
    *pguidCommandName = m_clsid;
    return S_OK;
}

IFACEMETHODIMP VeqloQuickCommand::GetState(IShellItemArray* psiItemArray, BOOL,
                                          EXPCMDSTATE* pCmdState)
{
    if (!pCmdState) return E_POINTER;
    *pCmdState = ECS_ENABLED;

    if (psiItemArray)
    {
        DWORD count = 0;
        if (SUCCEEDED(psiItemArray->GetCount(&count)) && count == 0)
            *pCmdState = ECS_HIDDEN;
    }
    return S_OK;
}

IFACEMETHODIMP VeqloQuickCommand::Invoke(IShellItemArray* psiItemArray, IBindCtx*)
{
    if (IsParent()) return S_OK; // parent only opens the submenu
    return LaunchVeqloQuickAction(m_verb, psiItemArray) ? S_OK : E_FAIL;
}

IFACEMETHODIMP VeqloQuickCommand::GetFlags(EXPCMDFLAGS* pFlags)
{
    if (!pFlags) return E_POINTER;
    *pFlags = IsParent() ? ECF_HASSUBCOMMANDS : ECF_DEFAULT;
    return S_OK;
}

IFACEMETHODIMP VeqloQuickCommand::EnumSubCommands(IEnumExplorerCommand** ppEnum)
{
    if (!ppEnum) return E_POINTER;
    *ppEnum = nullptr;
    if (!IsParent()) return E_NOTIMPL;

    VeqloQuickEnumCommands* pEnum = new (std::nothrow) VeqloQuickEnumCommands();
    if (!pEnum) return E_OUTOFMEMORY;

    *ppEnum = static_cast<IEnumExplorerCommand*>(pEnum);
    return S_OK;
}

// ---------------------------------------------------------------------------
// VeqloQuickEnumCommands
// ---------------------------------------------------------------------------
VeqloQuickEnumCommands::VeqloQuickEnumCommands() : m_refCount(1), m_currentIndex(0)
{
    InterlockedIncrement(&g_serverLocks);
    for (size_t i = 1; i < ARRAYSIZE(kCommands); i++)
    {
        IExplorerCommand* command = CreateVeqloQuickCommand(*kCommands[i].Clsid);
        if (command) m_commands.push_back(command);
    }
}

VeqloQuickEnumCommands::~VeqloQuickEnumCommands()
{
    for (IExplorerCommand* command : m_commands)
    {
        if (command) command->Release();
    }
    InterlockedDecrement(&g_serverLocks);
}

IFACEMETHODIMP VeqloQuickEnumCommands::QueryInterface(REFIID riid, void** ppv)
{
    if (!ppv) return E_POINTER;
    *ppv = nullptr;

    if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IEnumExplorerCommand))
    {
        *ppv = static_cast<IEnumExplorerCommand*>(this);
        AddRef();
        return S_OK;
    }
    return E_NOINTERFACE;
}

IFACEMETHODIMP_(ULONG) VeqloQuickEnumCommands::AddRef()
{
    return InterlockedIncrement(&m_refCount);
}

IFACEMETHODIMP_(ULONG) VeqloQuickEnumCommands::Release()
{
    ULONG count = InterlockedDecrement(&m_refCount);
    if (count == 0) delete this;
    return count;
}

IFACEMETHODIMP VeqloQuickEnumCommands::Next(ULONG celt, IExplorerCommand** pUICommand,
                                            ULONG* pceltFetched)
{
    if (!pUICommand) return E_POINTER;
    if (celt == 0)
    {
        if (pceltFetched) *pceltFetched = 0;
        return S_OK;
    }

    ULONG fetched = 0;
    while (m_currentIndex < m_commands.size() && fetched < celt)
    {
        pUICommand[fetched] = m_commands[m_currentIndex];
        pUICommand[fetched]->AddRef();
        m_currentIndex++;
        fetched++;
    }

    if (pceltFetched) *pceltFetched = fetched;
    return (fetched == celt) ? S_OK : S_FALSE;
}

IFACEMETHODIMP VeqloQuickEnumCommands::Skip(ULONG celt)
{
    size_t remaining = m_commands.size() - m_currentIndex;
    if (celt > remaining)
    {
        m_currentIndex = m_commands.size();
        return S_FALSE;
    }
    m_currentIndex += celt;
    return S_OK;
}

IFACEMETHODIMP VeqloQuickEnumCommands::Reset()
{
    m_currentIndex = 0;
    return S_OK;
}

IFACEMETHODIMP VeqloQuickEnumCommands::Clone(IEnumExplorerCommand** ppEnum)
{
    if (!ppEnum) return E_POINTER;
    *ppEnum = nullptr;

    VeqloQuickEnumCommands* pClone = new (std::nothrow) VeqloQuickEnumCommands();
    if (!pClone) return E_OUTOFMEMORY;

    pClone->m_currentIndex = m_currentIndex;
    *ppEnum = static_cast<IEnumExplorerCommand*>(pClone);
    return S_OK;
}
