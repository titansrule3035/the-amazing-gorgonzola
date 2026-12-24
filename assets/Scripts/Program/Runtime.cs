using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using static EditorObject;
using FileAccess = Godot.FileAccess;
using LayerData = LevelData.LayerData;
using ObjectData = LevelData.ObjectData;
using OnOffAssetData = LevelData.OnOffAssetData;
using OnOffBlockData = LevelData.OnOffBlockData;
using OnOffSwitchMasterData = LevelData.OnOffSwitchMasterData;
using Path = System.IO.Path;
using TileData = LevelData.TileData;

public partial class Runtime : Node2D
{
    // singleton
    private static Runtime instance;

    // game state
    public bool justBooted = true;
    public bool ranWithSplash = false;
    public bool fullscreen = true;
    public static bool editorMode = false;

    [Export]
    public bool _editorMode
    {
        get => editorMode;
        set { editorMode = value; }
    }

    // - settings
    private static SettingsData settingsData = new();

    // debug
    [Export] public string launchCommand = string.Empty;

    // game mode references
    public Node2D gameContainer;
    [Export] PackedScene gameScene;
    Vector2I gameRes = new(1248, 832);

    // editor mode references
    [ExportableProp] public Node2D editorContainer { get; set; }
    [Export] PackedScene editorScene;
    Vector2I editorRes = new(1728, 864);

    // level import/export references
    public string filePath = string.Empty;
    string levelRootPath;
    LevelData level;
    [Export] public Godot.Collections.Dictionary<string, PackedScene> LevelMechanicScenes { get; set; } = new();
    [Export] public Godot.Collections.Dictionary<string, PackedScene> CloneScenes { get; set; } = new();
    [Export] public Godot.Collections.Dictionary<string, PackedScene> HazardScenes { get; set; } = new();
    [Export] public Godot.Collections.Dictionary<string, PackedScene> OnOffScenes { get; set; } = new();
    [Export] public Godot.Collections.Dictionary<string, PackedScene> NPCScenes { get; set; } = new();

    // import/export events
    public event Action<string>? OnLevelSaved;
    public event Action<string>? OnFilePicked;
    public event Action? OnLevelImported;

    // cursor info
    [Export] Godot.Collections.Dictionary<string, Texture2D> cursorCache = new();

    private static readonly Input.CursorShape[] AllShapes =
    {
        Input.CursorShape.Arrow,
        Input.CursorShape.Ibeam,
        Input.CursorShape.PointingHand,
        Input.CursorShape.Cross,
        Input.CursorShape.Wait,
        Input.CursorShape.Busy,
        Input.CursorShape.Drag,
        Input.CursorShape.CanDrop,
        Input.CursorShape.Forbidden,
        Input.CursorShape.Vsize,
        Input.CursorShape.Hsize,
        Input.CursorShape.Bdiagsize,
        Input.CursorShape.Fdiagsize,
        Input.CursorShape.Move,
        Input.CursorShape.Vsplit,
        Input.CursorShape.Hsplit,
        Input.CursorShape.Help
    };

    // game directories and log file
    // user data
    // - save file
    private static string saveFile = "save.dat";

    // - logging
    private static string logFilePath = "LOG", logFile = "console_log.txt";

    // - program flags
    private static string progFlagsPath = "PROGFLAGS", debugFile = "supersecretdebugvariablenobodyknowsaboutexceptmeakathedeveloperwhoissuperawesomeandcool.youllneverguesswhatvalueissupposedtobeinheremwahahahahaha";

    // - program settings
    private static string progSettingsPath = "PROGSETTINGS", settingsFile = "settings.json";

    // documents
    // - log dumps
    private static string logDumpPath = "LOGDUMPS";

    // - levels
    private static string tagLevelsPath = "TAGLEVELS";

    // cache
    bool wasOpen;
    BaseButton hoveredButton;


    public override void _Ready()
    {
        if (instance != null)
        {
            DebugManager.Log("More than one instance of Runtime was found, deleting this one...", "RuntimeScript");
            QueueFree();
            return;
        }

        instance = this;

        DebugManager.BuildCommands();

        GetTree().NodeAdded += CheckForHookableButtons;

        // Handle buttons that already exist in the scene.
        SetButtonCursorRecursive(GetTree().Root);

        HookExistingButtons(GetTree().Root);

        if (!cursorCache.TryGetValue("Point", out Texture2D texture) || texture == null)
        {
            DebugManager.Log("No texture mapped for type 'Point' in cursor cache.", "Runtime");
        }

        levelRootPath = _editorMode ? "editor/main/level" : "game/main/level";
        gameContainer = GetNode<Node2D>("game");
        editorContainer = GetNode<Node2D>("editor");

        if (_editorMode)
        {
            SwitchToEditor(false);
        }
        else
        {
            SwitchToGame(false);
        }
    }

    public override void _Process(double delta)
    {
        levelRootPath = _editorMode ? "editor/main/level" : "game/main/level";

        if (hoveredButton != null && (!IsInstanceValid(hoveredButton) || hoveredButton.Disabled || !hoveredButton.IsVisibleInTree()))
        {
            hoveredButton = null;

            if (GetNodeOrNull<LevelEditorMain>("editor/main") != null)
            {
                ApplyCursor(GetNode<EditorObject>("editor/main/EditorObject").currentCursorMode.ToString());
            }
            else
            {
                ApplyCursor("Mouse");
            }
        }

        if (DebugManager.debug)
        {
            if (Input.IsActionPressed("ctrl"))
            {
                if (Input.IsActionJustPressed("open_console"))
                {
                    DebugManager.debugConsoleActive = !DebugConsole.GetInstance().Visible;
                }
            }

            DebugConsole.GetInstance().SetActive(DebugManager.debugConsoleActive);

            if (DebugConsole.focusedOnConsole && Input.IsActionJustPressed("return"))
            {
                DebugManager.ProcessCommand(DebugConsole.GetInstance().GetInputText());

                DebugConsole.GetInstance().ClearInputText();
            }
        }
        else
        {
            DebugManager.debugConsoleActive = false;
        }
    }

    private void CheckForHookableButtons(Node node)
    {
        // NodeAdded fires for every node individually, so no recursion needed here
        if (node is BaseButton button)
        {
            HookButton(button);
        }
    }

    private void HookExistingButtons(Node node)
    {
        if (node is BaseButton button)
        {
            HookButton(button);
        }

        foreach (Node child in node.GetChildren())
        {
            HookExistingButtons(child);
        }
    }

    public void OnLevelSkipped()
    {
        GlobalGameManager ggm = GlobalGameManager.GetInstance();
        ggm.OnNextLevelLoaded -= OnLevelSkipped;
        ggm.canMove = true;
    }

    private void HookButton(BaseButton button)
    {
        // Guard against double-hooking (e.g. node reparented -> NodeAdded fires again)
        if (button.HasMeta("cursor_hooked"))
        {
            return;
        }

        button.SetMeta("cursor_hooked", true);

        button.MouseEntered += () => OnButtonMouseEntered(button);
        button.MouseExited += () => OnButtonMouseExited(button);
    }

    private void OnButtonMouseEntered(BaseButton button)
    {
        if (button.Disabled)
        {
            return; // disabled buttons keep the current cursor
        }

        hoveredButton = button;
        ApplyCursor("Point");
    }

    private void OnButtonMouseExited(BaseButton button)
    {
        // Only react if this is the button we think we're on
        if (hoveredButton != button)
        {
            return;
        }

        hoveredButton = null;

        if (GetNodeOrNull<LevelEditorMain>("editor/main") != null)
        {
            ApplyCursor(GetNode<EditorObject>("editor/main/EditorObject").currentCursorMode.ToString());
        }
        else
        {
            ApplyCursor("Mouse");
        }
    }

    private void SetButtonCursorRecursive(Node node)
    {
        if (node is BaseButton button)
        {
            button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        }

        foreach (Node child in node.GetChildren())
        {
            SetButtonCursorRecursive(child);
        }
    }

    public void SwitchToEditor(bool fade)
    {
        _editorMode = true;

        if (HasNode("editor/main"))
        {
            DebugManager.Log("Attempting to switch to game mode, but game mode currently exists.", "RuntimeService");
        }
        else
        {
            if (fade)
            {
                FadePanel fadePanel = FadePanel.GetInstance();

                fadePanel.OnFadeOut += OnFadeOut;

                fadePanel.FadeOut();
            }
            else
            {
                SwitchModes();
            }

            level = new LevelData();
        }
    }

    public void SwitchToGame(bool fade)
    {
        _editorMode = false;

        if (HasNode("game/main"))
        {
            DebugManager.Log("Attempting to switch to game mode, but game mode currently exists.", "RuntimeService");
        }
        else
        {
            if (fade)
            {
                FadePanel fadePanel = FadePanel.GetInstance();

                fadePanel.OnFadeOut += OnFadeOut;

                fadePanel.FadeOut();
            }
            else
            {
                SwitchModes();
            }
        }
    }

    private async void OnFadeOut()
    {
        SwitchModes();

        FadePanel fadePanel = FadePanel.GetInstance();

        fadePanel.FadeIn(fadePanel.fadeinTime);

        FadePanel.GetInstance().OnFadeOut -= OnFadeOut;
    }

    private async void SwitchModes()
    {
        GetTree().AutoAcceptQuit = true;

        Node2D mode;
        Node2D oldMode = _editorMode ? gameContainer : editorContainer;
        Node2D target = _editorMode ? editorContainer : gameContainer;
        Window window = GetWindow();
        Vector2I targetRes = _editorMode ? editorRes : gameRes;

        foreach (Node child in oldMode.GetChildren())
        {
            child.QueueFree();
        }

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        mode = _editorMode ? editorScene.Instantiate<Node2D>() : gameScene.Instantiate<Node2D>();

        window.ContentScaleMode = Window.ContentScaleModeEnum.Viewport;
        window.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
        window.ContentScaleSize = targetRes;

        SetWindowMode(fullscreen);

        ProjectSettings.SetSetting("application/boot_splash/bg_color", _editorMode ? Colors.Transparent : Colors.Black);

        if (_editorMode)
        {
            ApplyCursor(CursorMode.Place.ToString());
        }
        else
        {
            window.Title = "The Amazing Gorgonzola";
            ApplyCursor(CursorMode.Mouse.ToString());
        }

        if (ranWithSplash && !FadePanel.GetInstance().IsFading)
        {
            FadePanel.GetInstance().FadeIn();
        }
        else if (!ranWithSplash && justBooted)
        {
            FadePanel.GetInstance().SetClear();
            justBooted = false;
        }

        target.AddChild(mode);
    }

    public void SetWindowMode(bool fullscreen)
    {
        Window window = GetWindow();

        window.Mode = fullscreen ? Window.ModeEnum.ExclusiveFullscreen : Window.ModeEnum.Windowed;

        window.Transparent = true;
        GetViewport().TransparentBg = true;
        this.fullscreen = fullscreen;
    }

    /// <summary>
    /// Returns the path of the save file, creates one if nonexistent
    /// </summary>
    /// <returns></returns>
    public static string GetSavePath()
    {
        string saveFilePath = Path.Combine(OS.GetUserDataDir(), saveFile);

        if (!File.Exists(saveFilePath))
        {
            using Godot.FileAccess file = Godot.FileAccess.Open(saveFilePath, Godot.FileAccess.ModeFlags.Write);

            if (file == null)
            {
                Error error = Godot.FileAccess.GetOpenError();

                DebugManager.Log($"Failed to create log file '{saveFilePath}': {error}", "Runtime", true);
                DebugManager.Log($"Could not create log file: {saveFilePath}", "Runtime", true);
            }
        }

        return saveFilePath;
    }

    /// <summary>
    /// Creates a file in the log dump directory with a timestamped name and returns the path to the file for writing.
    /// </summary>
    /// <returns></returns>
    public static string CreateLogDump()
    {
        string logDirectory = InitializeLogDumpsPath();

        try
        {
            Directory.CreateDirectory(logDirectory);
        }
        catch (Exception e)
        {
            DebugManager.Log($"Failed to create log directory '{logDirectory}': {e.Message}", "Runtime", true, true);
            throw;
        }

        string logFileName = $"log_dump_{DebugManager.GetCurrentDateTimeFormatted()}.txt";
        string logPath = Path.Combine(logDirectory, logFileName);

        using Godot.FileAccess file = Godot.FileAccess.Open(logPath, Godot.FileAccess.ModeFlags.Write);

        if (file == null)
        {
            Error error = Godot.FileAccess.GetOpenError();

            DebugManager.Log($"Failed to create log file '{logPath}': {error}", "Runtime", true);
            DebugManager.Log($"Could not create log file: {logPath}", "Runtime", true);
        }

        return logPath;
    }

    /// <summary>
    /// Gets the path to the console's log file, creates one if it doesn't exist.
    /// </summary>
    /// <returns></returns>
    public static string GetLogPath()
    {
        string logPath = Path.Combine(InitializeLogPath(), logFile);

        if (!File.Exists(logPath))
        {
            using Godot.FileAccess file = Godot.FileAccess.Open(logPath, Godot.FileAccess.ModeFlags.Write);

            if (file == null)
            {
                Error error = Godot.FileAccess.GetOpenError();

                DebugManager.Log($"Failed to create log file '{logPath}': {error}", "Runtime", true);
                DebugManager.Log($"Could not create log file: {logPath}", "Runtime", true);
            }
        }

        return logPath;
    }

    /// <summary>
    /// Initializes Console Log Directory in User Data.
    /// </summary>
    /// <returns>The path to the log directory.</returns>
    public static string InitializeLogPath()
    {
        string logDirectory = Path.Combine(OS.GetUserDataDir(), logFilePath);

        if (!Directory.Exists(logDirectory))
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
            }
            catch (Exception e)
            {
                DebugManager.Log($"Failed to create user data log directory '{logDirectory}': {e.Message}", "Runtime", true, true);
                return string.Empty;
            }
        }

        return logDirectory;
    }

    /// <summary>
    /// Initializes Console Dump Directory in Documents and returns the path.
    /// </summary>
    /// <returns>The path of the log directory.</returns>
    public static string InitializeLogDumpsPath()
    {
        string documentsPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments);
        string logDirectory = Path.Combine(documentsPath, "The Amazing Gorgonzola", logDumpPath);
        if (!Directory.Exists(logDirectory))
        {
            try
            {
                Directory.CreateDirectory(logDirectory);
            }
            catch (Exception e)
            {
                DebugManager.Log($"Failed to create documents log directory '{logDirectory}': {e.Message}", "Runtime", true, true);
                return string.Empty;
            }
        }

        return logDirectory;
    }

    /// <summary>   
    /// Initializes the PROGFLAGS directory in the user data folder and returns the path to it.
    /// </summary>
    /// <returns>The path to the program flags directory</returns>
    public static string InitializeProgFlagsPath()
    {
        string progFlagsDirectory = Path.Combine(OS.GetUserDataDir(), progFlagsPath);
        if (!DirAccess.DirExistsAbsolute(progFlagsDirectory))
        {
            Error error = DirAccess.MakeDirRecursiveAbsolute(progFlagsDirectory);

            if (error != Error.Ok)
            {
                DebugManager.Log($"Failed to create directory. Error: {error}", "Runtime", true);
            }
        }

        return progFlagsDirectory;
    }

    /// <summary>
    /// Checks for the existence of a debug permission file and then checks that file's contents
    /// </summary>
    /// <returns>False if the file does not exist or if the contents are unexpected, true if file exist and gives a valid response.</returns>
    public static bool CheckIfDebugKeyExists()
    {
        string debugFilePath = Path.Combine(InitializeProgFlagsPath(), debugFile);
        if (!File.Exists(debugFilePath))
        {
            return false;
        }

        if (File.ReadAllText(debugFilePath).Trim() != "1")
        {
            return false;
        }

        return true;
    }

    /// <summary>   
    /// Initializes the PROGSETTINGS directory in the user data folder and returns the path to it.
    /// </summary>
    /// <returns>The path to the program settings directory</returns>
    public static string InitializeProgSettingsPath()
    {
        string progSettingsDirectory = Path.Combine(OS.GetUserDataDir(), progSettingsPath);
        if (!DirAccess.DirExistsAbsolute(progSettingsDirectory))
        {
            Error error = DirAccess.MakeDirRecursiveAbsolute(progSettingsDirectory);

            if (error != Error.Ok)
            {
                DebugManager.Log($"Failed to create directory. Error: {error}", "Runtime", true);
            }
        }

        return progSettingsDirectory;
    }

    /// <summary>
    /// Gets the path to the console's log file, creates one if it doesn't exist.
    /// </summary>
    /// <returns></returns>
    public static string GetSettingsPath()
    {
        string settingsPath = Path.Combine(InitializeProgSettingsPath(), settingsFile);

        if (!File.Exists(settingsPath))
        {
            using Godot.FileAccess file = Godot.FileAccess.Open(settingsPath, Godot.FileAccess.ModeFlags.Write);

            if (file == null)
            {
                Error error = Godot.FileAccess.GetOpenError();

                DebugManager.Log($"Error creating settings file at '{settingsPath}':\n{error}", "Runtime", true);
                DebugManager.Log($"Could not create settings file.", "Runtime", true);
            }
        }

        return settingsPath;
    }

    public static void SetValueToSettings(string propertyName, object value)
    {
        PropertyInfo property = settingsData.GetType().GetProperty(propertyName);

        if (property == null || !property.CanWrite)
        {
            DebugManager.Log($"Setting \"{propertyName}\" does not exist or cannot be modified.", "SettingsService", true, true);
            return;
        }

        if (value == null || !property.PropertyType.IsInstanceOfType(value))
        {
            DebugManager.Log($"Invalid value type for setting \"{propertyName}\".", "SettingsService", true, true);
            return;
        }

        property.SetValue(settingsData, value);
        settingsData.SetValueToJson(propertyName, value);
    }

    public static T GetValueFromSettings<T>(string propertyName, T defaultValue)
    {
        PropertyInfo property = settingsData.GetType().GetProperty(propertyName);

        if (property == null || !property.CanRead)
        {
            DebugManager.Log($"Setting \"{propertyName}\" does not exist or cannot be read.", "SettingsService", true, true);
            return defaultValue;
        }

        object value = settingsData.GetValueFromJson(propertyName);

        if (value is T validValue)
        {
            property.SetValue(settingsData, validValue);
            return validValue;
        }

        DebugManager.Log($"Invalid value for setting \"{propertyName}\". Using default value.", "SettingsService", true, true);

        SetValueToSettings(propertyName, defaultValue);

        return defaultValue;
    }

    public static string GetLevelsDirectory()
    {
        // OS.GetUserDataDir() is already an absolute OS path, in editor and release
        string documentsPath = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments);
        string levelsDirectory = Path.Combine(documentsPath, "The Amazing Gorgonzola", tagLevelsPath);

        if (!Directory.Exists(levelsDirectory))
        {
            try
            {
                Directory.CreateDirectory(levelsDirectory);
            }
            catch (Exception e)
            {
                DebugManager.Log($"Failed to create levels directory '{levelsDirectory}': {e.Message}", "Runtime", true, true);
                return string.Empty;
            }
        }

        return levelsDirectory;
    }

    public void SaveLevel(string filePath)
    {
        LevelData data = new();
        Node2D levelRoot = GetTree().CurrentScene.GetNode<Node2D>(levelRootPath);

        // if the game is running, there may be some objects that we don't want to export
        // fix? save the tmp level to the path if game is running
        if (!GetTree().Paused)
        {
            string tmpPath = Path.Combine(OS.GetUserDataDir(), "tmp/.taglevel");

            //replace forward slashes with back slashes for valid path recognition
            tmpPath = tmpPath.Replace("/", "\\");

            try
            {
                File.Copy(tmpPath, filePath, true);
            }
            catch (Exception e)
            {
                DebugManager.Log($"Error copying tmp file to directory: {e.Message}", "RuntimeScriptService", true, true);
            }
        }
        else
        {
            foreach (Node2D tileMapLayer in levelRoot.GetNode<Node2D>("tiles").GetChildren())
            {
                if (tileMapLayer is not TileMapLayer layer)
                {
                    continue;
                }

                LayerData layerData = new()
                {
                    Name = layer.Name
                };

                foreach (Vector2I cell in layer.GetUsedCells())
                {
                    Vector2I atlas = layer.GetCellAtlasCoords(cell);

                    layerData.Tiles.Add(new TileData
                    {
                        X = cell.X,
                        Y = cell.Y,
                        SourceId = layer.GetCellSourceId(cell),
                        AtlasX = atlas.X,
                        AtlasY = atlas.Y,
                        Alternative = layer.GetCellAlternativeTile(cell)
                    });
                }

                data.Layers.Add(layerData);
            }

            Node2D assetsRoot = levelRoot.GetNode<Node2D>("level_assets");

            Node2D[] levelCategories = new Node2D[]
            {
                assetsRoot.GetNodeOrNull<Node2D>("level_mechanics"),
                assetsRoot.GetNodeOrNull<Node2D>("clones"),
                assetsRoot.GetNodeOrNull<Node2D>("hazards"),
                assetsRoot.GetNodeOrNull<Node2D>("on_off_assets"),
                assetsRoot.GetNodeOrNull<Node2D>("npcs"),
                assetsRoot.GetNodeOrNull<Node2D>("semi_solid_tiles")
            };

            foreach (Node2D parent in levelCategories)
            {
                if (parent != null)
                {
                    if (parent.Name == "level_mechanics")
                    {
                        foreach (Node2D child in parent.GetChildren())
                        {
                            ObjectData objData = new ObjectData(child.GetType().Name, child.GlobalPosition);
                            data.LevelMechanics.Add(objData);
                            SavePropsToData(child, ref objData);
                        }
                    }
                    else if (parent.Name == "clones")
                    {
                        foreach (Node2D child in parent.GetChildren())
                        {
                            ObjectData objData = new ObjectData(child.GetType().Name, child.GlobalPosition);
                            data.Clones.Add(objData);
                            SavePropsToData(child, ref objData);
                        }
                    }
                    else if (parent.Name == "hazards")
                    {
                        foreach (Node2D child in parent.GetChildren())
                        {
                            
                            ObjectData objData = new ObjectData(child.GetType().Name, child.GlobalPosition);
                            data.Hazards.Add(objData);
                            SavePropsToData(child, ref objData);
                            GD.Print($"Collection Direction: {data.Hazards[^1].Properties["Direction"].AsInt32()}");
                            GD.Print($"Stored Direction: {objData.Properties["Direction"].AsInt32()}");
                        }
                    }
                    else if (parent.Name == "on_off_assets")
                    {
                        bool foundMasterSwitch = false;
                        Godot.Collections.Array<Node> assets = parent.GetChildren();
                        Godot.Collections.Array<OnOffSwitch> switches = new();
                        for (int i = 0; i < assets.Count; i++)
                        {
                            Node asset = assets[i];
                            if (asset is OnOffBlock onOffBlock)
                            {
                                data.OnOffs.OnOffBlocks.Add(new OnOffBlockData(onOffBlock.green ? OnOffBlockData.blockTypes.green : OnOffBlockData.blockTypes.red, onOffBlock.GlobalPosition));
                            }
                            else if (asset is OnOffSwitchMaster masterSwitch)
                            {
                                data.OnOffs.OnOffSwitchMaster = new OnOffSwitchMasterData(masterSwitch.GetType().ToString(), masterSwitch.GlobalPosition, masterSwitch.opened);
                                foundMasterSwitch = true;
                            }
                            else if (asset is OnOffSwitch onOffSwitch && asset is not OnOffSwitchMaster)
                            {
                                switches.Add(onOffSwitch);
                            }
                        }

                        for (int j = 0; j < switches.Count; j++)
                        {
                            if (j == switches.Count - 1)
                            {
                                if (foundMasterSwitch)
                                {
                                    data.OnOffs.OnOffSwitches.Add(new ObjectData(switches[j].GetType().ToString(), switches[j].GlobalPosition));
                                }
                                else
                                {
                                    data.OnOffs.OnOffSwitchMaster = new OnOffSwitchMasterData(nameof(OnOffSwitchMaster), switches[j].GlobalPosition, switches[j].opened);
                                }
                            }
                            else
                            {
                                data.OnOffs.OnOffSwitches.Add(new ObjectData(switches[j].GetType().ToString(), switches[j].GlobalPosition));
                            }
                        }

                        data.OnOffs.State = OnOffManager.GetState();
                    }
                    else if (parent.Name == "npcs")
                    {
                        foreach (Npc npc in parent.GetChildren())
                        {
                            data.NPCs.Add(new ObjectData(npc.npcType.ToString(), npc.GlobalPosition));
                        }
                    }
                    else if (parent.Name == "semi_solid_tiles")
                    {
                        foreach (Node2D child in parent.GetChildren())
                        {
                            ObjectData objData = new ObjectData(child.GetType().Name, child.GlobalPosition);
                            data.SemiSolidTiles.Add(objData);
                            SavePropsToData(child, ref objData);
                        }
                    }
                }
            }

            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true
            });

            using FileAccess file = FileAccess.Open(filePath, FileAccess.ModeFlags.Write);

            file.StoreString(SaveManager.Encode(json));
        }

        OnLevelSaved.Invoke(filePath);
    }

    public async void FilePicked(string filePath)
    {
        this.filePath = filePath;

        if (!File.Exists(filePath))
        {
            DebugManager.Log($"File not found: {filePath}", "RuntimeLevelService");
            return;
        }

        string fileExtension = Path.GetExtension(filePath);

        if (fileExtension != ".taglevel")
        {
            DebugManager.Log($"Invalid format: {fileExtension}", "RuntimeLevelService");
            return;
        }

        string jsonString = Godot.FileAccess.GetFileAsString(filePath);

        try
        {
            ImportLevel(GetNode(levelRootPath), LevelData.Decode(jsonString));
            OnFilePicked?.Invoke(filePath);
        }
        catch (Exception exception)
        {
            DebugManager.Log("Invalid TAGLEVEL!", "Runtime", true, true);
            DebugManager.Log(exception, "Runtime", true, true);
        }
    }

    public void ImportLevel(Node levelRoot, string json)
    {
        JsonSerializerOptions options = new()
        {
            IncludeFields = true
        };

        options.Converters.Add(new VariantJsonConverter());

        LevelData data = JsonSerializer.Deserialize<LevelData>(json, options);

        if (data == null)
        {
            DebugManager.Log("Failed to parse TAGLEVEL.", "RuntimeLevelService");
            return;
        }

        ClearGroups();

        // reset state
        if (_editorMode)
        {
            EditorGameManager.GetInstance().levelCompleted = false;
        }
        else
        {
            GlobalGameManager.GetInstance().levelCompleted = false;
        }

        level = data;

        ImportTiles(levelRoot, data);
        ImportObjects(levelRoot, data);

        OnLevelImported?.Invoke();
    }

    public void ClearGroups()
    {
        if (GetNodeOrNull<Node2D>($"{levelRootPath}/level_assets") == null)
        {
            DebugManager.Log("No groups to clear!", "RuntimeLevelService");
            return;
        }

        Node levelRoot = _editorMode ? GetNode($"{levelRootPath}/level_assets") : GetNode($"{levelRootPath}/level_assets");
        foreach (Node node in levelRoot.GetChildren())
        {
            if (node.Name == "clones" || node.Name == "hazards" || node.Name == "on_off_assets" || node.Name == "level_mechanics" || node.Name == "npcs" || node.Name == "semi_solid_tiles")
            {
                foreach (Node node2 in node.GetChildren())
                {
                    node2.GetParent().RemoveChild(node2);
                    node2.QueueFree();
                }
            }
        }

        Node2D tilesGroup = GetTree().CurrentScene.GetNode<Node2D>($"{levelRootPath}/tiles");

        foreach (TileMapLayer tileMapLayer in tilesGroup.GetChildren())
        {
            tileMapLayer.Clear();
        }
    }

    private void ImportObjects(Node levelRoot, LevelData data)
    {
        Node2D assetsRoot = levelRoot.GetNode<Node2D>("level_assets");

        ImportObjectGroup(assetsRoot, "level_mechanics", data.LevelMechanics, LevelMechanicScenes);
        ImportObjectGroup(assetsRoot, "clones", data.Clones, CloneScenes);
        ImportObjectGroup(assetsRoot, "hazards", data.Hazards, HazardScenes);
        ImportOnOffGroup(assetsRoot, "on_off_assets", data.OnOffs, OnOffScenes);
        ImportObjectGroup(assetsRoot, "npcs", data.NPCs, NPCScenes);
        ImportObjectGroup(assetsRoot, "level_mechanics", data.SemiSolidTiles, LevelMechanicScenes);
    }

    private void ImportObjectGroup(Node2D assetsRoot, string groupNodeName, List<ObjectData> objects, Godot.Collections.Dictionary<string, PackedScene> sceneMap)
    {
        Node2D groupNode = assetsRoot.GetNodeOrNull<Node2D>(groupNodeName);

        if (groupNode == null)
        {
            DebugManager.Log($"No node named '{groupNodeName}' found under 'level_assets'. Skipping.", "RuntimeLevelService");
            return;
        }

        foreach (ObjectData obj in objects)
        {
            if (!sceneMap.TryGetValue(obj.Type, out PackedScene scene) || scene == null)
            {
                DebugManager.Log($"No scene mapped for type '{obj.Type}' in group '{groupNodeName}'. Skipping.", "RuntimeLevelService");
                continue;
            }

            Node2D instance = scene.Instantiate<Node2D>();

            LoadPropsFromData(instance, obj);

            groupNode.AddChild(instance);

            instance.AddToGroup("editor_placeable");
        }
    }

    public void LoadPropsFromData(Node2D target, Godot.Collections.Dictionary<string, Variant> properties)
    {
        Type targetType = target.GetType();
        
        foreach (string fieldName in properties.Keys)
        {
            Variant value = properties[fieldName];

            PropertyInfo property = targetType.GetProperty(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (property == null)
            {
                DebugManager.Log($"Property '{fieldName}' does not exist in {targetType.Name}.", "Runtime", true, true);

                continue;
            }

            // Check for our attribute
            if (property.GetCustomAttribute<ExportableProp>() == null)
            {
                continue;
            }

            if (property.CanWrite)
            {
                try
                {
                    object convertedValue = typeof(Variant).GetMethod(nameof(Variant.As)).MakeGenericMethod(property.PropertyType).Invoke(value, null);

                    property.SetValue(target, convertedValue);
                }
                catch (Exception e)
                {
                    DebugManager.Log($"Failed to load property \"{fieldName}\" into type {targetType.Name}: {e.Message}", "Runtime", true, true);
                }
            }
        }
    }

        public void LoadPropsFromData(Node2D target, ObjectData objData)
    {
        target.GlobalPosition = new Vector2(objData.Position.X, objData.Position.Y);

        target.Name = objData.Type;

        Type targetType = target.GetType();
        
        foreach (string fieldName in objData.Properties.Keys)
        {
            Variant value = objData.Properties[fieldName];

            PropertyInfo property = targetType.GetProperty(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (property == null)
            {
                DebugManager.Log($"Property '{fieldName}' does not exist in {targetType.Name}.", "Runtime", true, true);

                continue;
            }

            // Check for our attribute
            if (property.GetCustomAttribute<ExportableProp>() == null)
            {
                continue;
            }

            if (property.CanWrite)
            {
                try
                {
                    object convertedValue = typeof(Variant).GetMethod(nameof(Variant.As)).MakeGenericMethod(property.PropertyType).Invoke(value, null);

                    property.SetValue(target, convertedValue);

                    if (target.GetType() == typeof(MissileMortyLauncher))
                    {
                            if (objData.Properties.TryGetValue("Direction", out Variant direction))
                            {
                                GD.Print($"After JSON deserialization: {direction.AsInt32()}");
                                GD.Print($"Variant type: {direction.VariantType}");
                            }
                            else
                            {
                                GD.Print("Direction is missing after JSON deserialization.");
                            }
                    }
                }
                catch (Exception e)
                {
                    DebugManager.Log($"Failed to load property \"{fieldName}\" into type {targetType.Name}: {e.Message}", "Runtime", true, true);
                }
            }
        }
    }

    
    public void SavePropsToData(Node2D target, ref ObjectData objData)
    {
        Type targetType = target.GetType();

        PropertyInfo[] properties = targetType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        foreach (PropertyInfo property in properties)
        {
            if (property.GetCustomAttribute<ExportableProp>() == null)
            {
                continue;
            }

            object value = property.GetValue(target);

            try
            {
                MethodInfo fromMethod = typeof(Variant).GetMethods().First(method => method.Name == nameof(Variant.From) && method.IsGenericMethod && method.GetParameters().Length == 1);

                Variant variant = (Variant)fromMethod.MakeGenericMethod(property.PropertyType).Invoke(null, new[] { value });

                objData.Properties[property.Name] = variant;
            }
            catch (Exception e)
            {
                DebugManager.Log($"Failed to save property '{property.Name}' from type {targetType.Name}: {e.Message}", "Runtime", true, true);
            }
        }
    }


    private void ImportOnOffGroup(Node2D assetsRoot, string groupNodeName, OnOffAssetData asset, Godot.Collections.Dictionary<string, PackedScene> sceneMap)
    {
        Node2D groupNode = assetsRoot.GetNodeOrNull<Node2D>(groupNodeName);
        bool foundMasterSwitch = false;
        if (groupNode == null)
        {
            DebugManager.Log($"No node named '{groupNodeName}' found under 'level_assets'.", "RuntimeLevelService");
            return;
        }

        if (asset == null)
        {
            return;
        }

        // Pull state, set to false if nonexistent
        bool? state = asset.State;
        if (state == null)
        {
            state = false;
        }

        // Master
        if (asset.OnOffSwitchMaster != null && sceneMap.TryGetValue(nameof(OnOffSwitchMaster), out PackedScene masterScene))
        {
            foundMasterSwitch = true;

            OnOffSwitchMaster master = masterScene.Instantiate<OnOffSwitchMaster>();

            master.GlobalPosition = asset.OnOffSwitchMaster.Position;

            master.Name = asset.OnOffSwitchMaster.Type;

            groupNode.AddChild(master);

            master.AddToGroup("editor_placeable");

            master.SetState(state.Value);
        }

        // Switch
        List<ObjectData> switches = asset.OnOffSwitches;
        for (int i = 0; i < switches.Count; i++)
        {
            ObjectData switchData = switches[i];
            if (i == switches.Count - 1)
            {
                if (!foundMasterSwitch)
                {
                    if (!sceneMap.TryGetValue(nameof(OnOffSwitchMaster), out PackedScene backupScene))
                    {
                        DebugManager.Log($"No scene mapped for type '{nameof(OnOffSwitchMaster)}'.", "RuntimeLevelService");
                        continue;
                    }

                    OnOffSwitchMaster master = backupScene.Instantiate<OnOffSwitchMaster>();

                    master.GlobalPosition = switchData.Position;

                    master.Name = nameof(OnOffSwitchMaster);

                    groupNode.AddChild(master);

                    master.AddToGroup("editor_placeable");

                    master.SetState(state.Value);
                }
                else
                {
                    if (!sceneMap.TryGetValue(switchData.Type, out PackedScene switchScene))
                    {
                        DebugManager.Log($"No scene mapped for type '{switchData.Type}'.", "RuntimeLevelService");
                        continue;
                    }

                    Node2D onOffSwitch = switchScene.Instantiate<Node2D>();

                    onOffSwitch.GlobalPosition = switchData.Position;

                    onOffSwitch.Name = switchData.Type;

                    groupNode.AddChild(onOffSwitch);

                    onOffSwitch.AddToGroup("editor_placeable");
                }
            }
            else
            {
                if (!sceneMap.TryGetValue(switchData.Type, out PackedScene switchScene))
                {
                    DebugManager.Log($"No scene mapped for type '{switchData.Type}'.", "RuntimeLevelService");
                    continue;
                }

                Node2D onOffSwitch = switchScene.Instantiate<Node2D>();

                onOffSwitch.GlobalPosition = switchData.Position;

                onOffSwitch.Name = switchData.Type;

                groupNode.AddChild(onOffSwitch);

                onOffSwitch.AddToGroup("editor_placeable");
            }
        }

        // Blocks
        if (asset.OnOffBlocks != null)
        {
            foreach (OnOffBlockData blockData in asset.OnOffBlocks)
            {
                if (!sceneMap.TryGetValue(blockData.blockType.ToString(), out PackedScene blockScene))
                {
                    DebugManager.Log($"No scene mapped for type '{blockData.blockType.ToString()}'.", "RuntimeLevelService");
                    continue;
                }

                Node2D block = blockScene.Instantiate<Node2D>();

                block.GlobalPosition = blockData.Position;

                block.Name = blockData.blockType.ToString();

                groupNode.AddChild(block);

                block.AddToGroup("editor_placeable");

                (block as OnOffBlock).RefreshState();
            }
        }
    }

    private void ImportTiles(Node levelRoot, LevelData data)
    {
        Node2D tilesRoot = levelRoot.GetNode<Node2D>("tiles");

        foreach (LayerData layerData in data.Layers)
        {
            TileMapLayer layer = tilesRoot.GetNodeOrNull<TileMapLayer>(layerData.Name);

            if (layer == null)
            {
                DebugManager.Log($"No TileMapLayer named '{layerData.Name}' found under 'tiles'. Skipping.", "Runtime");
                continue;
            }

            // Clear existing cells so re-importing doesn't leave stale tiles behind
            layer.Clear();

            foreach (TileData tile in layerData.Tiles)
            {
                layer.SetCell(new Vector2I(tile.X, tile.Y), tile.SourceId, new Vector2I(tile.AtlasX, tile.AtlasY), tile.Alternative);
            }
        }
    }

    public void ExportLevelAsScene(string folderPath)
    {
        Node duplicatedRoot = GetNode<Node>(levelRootPath).Duplicate((int)(Node.DuplicateFlags.Signals | Node.DuplicateFlags.Groups | Node.DuplicateFlags.Scripts));

        // Make every descendant owned by the new root so Pack() includes it
        SetOwnerRecursive(duplicatedRoot, duplicatedRoot);

        PackedScene packedScene = new PackedScene();
        Error packError = packedScene.Pack(duplicatedRoot);

        duplicatedRoot.Free(); // not added to the tree, so Free() is correct (see below)

        if (packError != Error.Ok)
        {
            DebugManager.Log($"Failed to pack cloned scene: {packError}", "Runtime");
            return;
        }

        string path = $"{folderPath}/{DebugManager.GetCurrentDateTimeFormatted()}.tscn";
        Error saveError = ResourceSaver.Save(packedScene, path);
        if (saveError != Error.Ok)
        {
            DebugManager.Log($"Failed to save: {saveError}, ", "Runtime", true);
        }
    }

    private void SetOwnerRecursive(Node node, Node owner)
    {
        if (node != owner)
        {
            node.Owner = owner;
        }

        foreach (Node child in node.GetChildren())
        {
            SetOwnerRecursive(child, owner);
        }
    }

    public void ApplyCursor(string mode)
    {
        if (mode == "Null")
        {
            foreach (var shape in AllShapes)
            {
                Input.SetCustomMouseCursor(null, shape);
            }

            return;
        }

        if (!cursorCache.TryGetValue(mode, out Texture2D texture) || texture == null)
        {
            DebugManager.Log($"No texture mapped for type '{mode}' in cursor cache.", "Runtime");
            foreach (var shape in AllShapes)
            {
                Input.SetCustomMouseCursor(null, shape);
            }

            return;
        }

        Vector2 hotspot = mode == "Select" ? new Vector2(16, 16) : Vector2.Zero;

        foreach (var shape in AllShapes)
        {
            Input.SetCustomMouseCursor(texture, shape, hotspot);
        }
    }

// Game control
// Set audio volume
    public void UpdateBusVolume(string busName, float linearVolume)
    {
        int busIndex = AudioServer.GetBusIndex(busName);

        float dbVolume = Mathf.LinearToDb(linearVolume);

        SetValueToSettings("MasterVolume", linearVolume / 100.0f);

        AudioServer.SetBusVolumeDb(busIndex, dbVolume);
    }

    public static Runtime GetInstance()
    {
        return instance;
    }
}