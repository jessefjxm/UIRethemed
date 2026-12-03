using System.Text.Json;
using Steamworks;

internal static class Program
{
    private const uint AppId = 294100;
    private const ulong CoreId = 3832843406;
    private const ulong RimSavesId = 1713367505;
    private const string InstalledMods = @"D:\Program\Steam\steamapps\common\RimWorld\Mods";

    private static bool createDone;
    private static CreateItemResult_t createResult;
    private static bool submitDone;
    private static SubmitItemUpdateResult_t submitResult;

    private static int Main(string[] args)
    {
        if (args.Length >= 2 && args[0] == "--delete")
        {
            return Delete(args[1]);
        }
        string manifestPath = args.Length > 0
            ? args[0]
            : @"D:\工作综合区\rimworld-mod-lab\UIRethemed\workshop\mods.json";
        bool dryRun = args.Contains("--dry-run");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "steam_appid.txt"), AppId.ToString());

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, WriteIndented = true };
        var mods = JsonSerializer.Deserialize<List<ModEntry>>(File.ReadAllText(manifestPath), options)
                   ?? throw new InvalidOperationException("mods.json is empty");

        if (!SteamAPI.Init())
        {
            Console.WriteLine("SteamAPI.Init() failed. Steam must be running in this Windows session and the appid 294100 must be owned.");
            return 1;
        }
        Console.WriteLine("SteamAPI.Init OK, user=" + SteamFriends.GetPersonaName());

        foreach (var mod in mods)
        {
            string installed = Path.Combine(InstalledMods, mod.folder);
            if (!Directory.Exists(installed))
            {
                Console.WriteLine($"SKIP {mod.folder}: {installed} missing");
                continue;
            }
            ulong id = 0;
            if (!string.IsNullOrWhiteSpace(mod.publishedFileId))
            {
                ulong.TryParse(mod.publishedFileId, out id);
            }
            if (dryRun)
            {
                Console.WriteLine($"DRY {mod.folder} -> {(id == 0 ? "(would create)" : id.ToString())}");
                continue;
            }
            if (id == 0)
            {
                id = CreateItem(mod.folder);
                if (id == 0)
                {
                    Console.WriteLine($"FAIL {mod.folder}: create item");
                    continue;
                }
                mod.publishedFileId = id.ToString();
                Save(manifestPath, mods, options);
                Console.WriteLine($"CREATED {mod.folder} -> {id}");
                // The item must exist before the first Submit; still update it below.
            }
            else
            {
                Console.WriteLine($"EXISTING {mod.folder} -> {id}");
            }

            if (dryRun)
            {
                continue;
            }

            string noteEn = string.IsNullOrWhiteSpace(mod.note_en) ? "Initial release" : mod.note_en;
            string noteZh = string.IsNullOrWhiteSpace(mod.note_zh) ? "初始发布" : mod.note_zh;
            bool en = Submit(id, mod.folder, installed, mod.name_en, File.ReadAllText(mod.description_en),
                mod.preview, "english", noteEn);
            if (!en)
            {
                Console.WriteLine($"FAIL {mod.folder}: English submit");
                continue;
            }
            bool zh = Submit(id, mod.folder, installed, mod.name_zh, File.ReadAllText(mod.description_zh),
                mod.preview, "schinese", noteZh);
            if (!zh)
            {
                Console.WriteLine($"WARN {mod.folder}: Chinese submit failed (English is up)");
            }
            AddDependency(id, CoreId);
            if (mod.folder == "UIRethemedLoadGame")
            {
                AddDependency(id, RimSavesId);
            }
            try { File.WriteAllText(Path.Combine(installed, "About", "PublishedFileId.txt"), id.ToString()); }
            catch (Exception ex) { Console.WriteLine("WARN installed PublishedFileId: " + ex.Message); }
            string repo = Path.Combine(@"D:\工作综合区\rimworld-mod-lab\UIRethemed", mod.folder, "About");
            if (Directory.Exists(repo))
            {
                File.WriteAllText(Path.Combine(repo, "PublishedFileId.txt"), id.ToString());
            }
            Console.WriteLine($"DONE {mod.folder} -> {id}");
        }

        Save(manifestPath, mods, options);
        SteamAPI.Shutdown();
        return 0;
    }


    private static bool deleteDone;
    private static DeleteItemResult_t deleteResult;

    private static int Delete(string idText)
    {
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "steam_appid.txt"), AppId.ToString());
        if (!SteamAPI.Init())
        {
            Console.WriteLine("SteamAPI.Init() failed");
            return 1;
        }
        if (!ulong.TryParse(idText, out ulong id))
        {
            Console.WriteLine("bad id");
            return 1;
        }
        var call = SteamUGC.DeleteItem(new PublishedFileId_t(id));
        var result = CallResult<DeleteItemResult_t>.Create(OnDelete);
        result.Set(call);
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (!deleteDone && DateTime.UtcNow < deadline)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(100);
        }
        Console.WriteLine("delete " + id + " result=" + (deleteDone ? deleteResult.m_eResult.ToString() : "timeout"));
        SteamAPI.Shutdown();
        return 0;
    }

    private static void OnDelete(DeleteItemResult_t result, bool ioFailure)
    {
        deleteResult = result;
        deleteDone = true;
    }

    private static ulong CreateItem(string folder)
    {
        createDone = false;
        createResult = default;
        var call = SteamUGC.CreateItem(new AppId_t(AppId), EWorkshopFileType.k_EWorkshopFileTypeCommunity);
        var result = CallResult<CreateItemResult_t>.Create(OnCreateItem);
        result.Set(call);
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (!createDone && DateTime.UtcNow < deadline)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(50);
        }
        if (!createDone)
        {
            Console.WriteLine("create callback timed out");
            return 0;
        }
        if (createResult.m_eResult != EResult.k_EResultOK)
        {
            Console.WriteLine("create result " + createResult.m_eResult + " legal=" + createResult.m_bUserNeedsToAcceptWorkshopLegalAgreement);
            return 0;
        }
        return createResult.m_nPublishedFileId.m_PublishedFileId;
    }

    private static void OnCreateItem(CreateItemResult_t result, bool ioFailure)
    {
        createResult = result;
        createDone = true;
        if (ioFailure)
        {
            Console.WriteLine("create IO failure");
        }
    }

    private static bool Submit(ulong id, string folder, string installed, string title, string description,
        string preview, string language, string note)
    {
        var handle = SteamUGC.StartItemUpdate(new AppId_t(AppId), new PublishedFileId_t(id));
        SteamUGC.SetItemTitle(handle, title);
        SteamUGC.SetItemDescription(handle, description);
        SteamUGC.SetItemContent(handle, installed);
        SteamUGC.SetItemPreview(handle, preview);
        SteamUGC.SetItemVisibility(handle, ERemoteStoragePublishedFileVisibility.k_ERemoteStoragePublishedFileVisibilityPublic);
        SteamUGC.SetItemTags(handle, new[] { "Mod", "1.7" });
        if (!string.IsNullOrEmpty(language))
        {
            SteamUGC.SetItemUpdateLanguage(handle, language);
        }
        submitDone = false;
        submitResult = default;
        var call = SteamUGC.SubmitItemUpdate(handle, note);
        var result = CallResult<SubmitItemUpdateResult_t>.Create(OnSubmit);
        result.Set(call);
        var deadline = DateTime.UtcNow.AddMinutes(5);
        while (!submitDone && DateTime.UtcNow < deadline)
        {
            SteamAPI.RunCallbacks();
            Thread.Sleep(100);
        }
        if (!submitDone)
        {
            Console.WriteLine($"submit {folder}/{language} timed out");
            return false;
        }
        if (submitResult.m_eResult != EResult.k_EResultOK)
        {
            Console.WriteLine($"submit {folder}/{language} result={submitResult.m_eResult} legal={submitResult.m_bUserNeedsToAcceptWorkshopLegalAgreement}");
            return false;
        }
        Console.WriteLine($"submitted {folder}/{language}");
        return true;
    }

    private static void OnSubmit(SubmitItemUpdateResult_t result, bool ioFailure)
    {
        submitResult = result;
        submitDone = true;
        if (ioFailure)
        {
            Console.WriteLine("submit IO failure");
        }
    }

    private static void AddDependency(ulong id, ulong dependency)
    {
        SteamAPICall_t call = SteamUGC.AddDependency(new PublishedFileId_t(id), new PublishedFileId_t(dependency));
        Console.WriteLine($"dependency {id} -> {dependency}: queued {call.m_SteamAPICall}");
    }

    private static void Save(string path, List<ModEntry> mods, JsonSerializerOptions options)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(mods, options));
    }

    private sealed class ModEntry
    {
        public string folder { get; set; }
        public string packageId { get; set; }
        public string name_en { get; set; }
        public string name_zh { get; set; }
        public string preview { get; set; }
        public string description_en { get; set; }
        public string description_zh { get; set; }
        public string note_en { get; set; }
        public string note_zh { get; set; }
        public string[] deps { get; set; }
        public string[] load_after { get; set; }
        public string publishedFileId { get; set; }
    }
}
