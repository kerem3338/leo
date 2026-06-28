/*
leo,

Small but usefull file explorer.

Written By: Kerem ATA (zoda)
Github: https://github.com/kerem3338
License: MIT

to anyone asking "Why leo has one giant file instead of seperated files?"
The answer is "idk"

*/
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using ArgD;

public static class Helpers {
	public static void AnyKeyToContinue() {
		Console.WriteLine("(Press any key to continue)");
		Console.ReadKey(true);
	}
}

public class State
{
	public string CurrentPath { get; set; }
	public bool Running { get; set; } = true;
	public int SelectedIndex { get; set; } = 0;
	public NotificationManager NotificationManager { get; set; }
	public Config Config => Config.Instance;
	public PromptHistory history;

	// Sorting state
	public string SortCriteria { get; set; } = "name";
	public bool SortReverse { get; set; } = false;
	public string FilterPattern { get; set; } = "";
	public string[] SortedEntries { get; set; } = null;

	public State() {
		history = new PromptHistory();
		AppDomain.CurrentDomain.ProcessExit += (s, e) => 
		{
			Config.Save();
		};
	}

	public string GetCurrentSelection()
	{
		try
		{
			string[] entries = Directory.GetFileSystemEntries(CurrentPath);

			if (SelectedIndex < 0 || SelectedIndex >= entries.Length)
				return null;

			return entries[SelectedIndex];
		}
		catch
		{
			return null;
		}
	}

	public void DirectoryGoUp()
	{
		string parentDir = Directory.GetParent(CurrentPath)?.FullName;
		if (parentDir != null)
		{
			CurrentPath = parentDir;
			SelectedIndex = 0;
			// reset sorting when changing directories
			SortedEntries = null;
		}
	}

	public void SetCurrentPath(string newPath)
	{
		if (string.IsNullOrEmpty(newPath))
			return;
		
		if (!Directory.Exists(newPath))
		{
			NotificationManager?.AddNotification($"Directory doesn't exist: {newPath}", 1500, ConsoleColor.Red);
			return;
		}
		
		CurrentPath = newPath;
		SelectedIndex = 0;
		SortedEntries = null; // reset sorting
		NotificationManager?.AddNotification($"Path: {Path.GetFileName(newPath)}", 800, ConsoleColor.Green);
	}

	public void SetSortCriteria(string criteria, bool reverse = false)
	{
		SortCriteria = criteria;
		SortReverse = reverse;
		SortedEntries = null; // force resort on next display
	}

	public void SetFilter(string pattern)
	{
		FilterPattern = pattern;
		SortedEntries = null;
	}

	public void ClearFilter()
	{
		FilterPattern = "";
		SortedEntries = null;
	}
}

public class History<T>
{
    private List<T> _items = new List<T>();
    private int _position = -1;
    private int _maxSize = 100;

    public History(int maxSize = 100)
    {
        _maxSize = maxSize;
    }

    public void Add(T item)
    {
        _items.Add(item);
        if (_items.Count > _maxSize)
            _items.RemoveAt(0);
        _position = _items.Count;
    }

    public T Previous()
    {
        if (_position > 0)
            _position--;
        return _position >= 0 && _position < _items.Count 
            ? _items[_position] 
            : default(T);
    }

    public T Next()
    {
        if (_position < _items.Count - 1)
            _position++;
        return _position >= 0 && _position < _items.Count 
            ? _items[_position] 
            : default(T);
    }

    public void Reset() => _position = _items.Count;
    public void Clear() { _items.Clear(); _position = -1; }
    public List<T> GetAll() => _items;
    public int Count => _items.Count;
}

public class PromptHistory
{
    private Dictionary<string, History<string[]>> _histories = new Dictionary<string, History<string[]>>();
    private int _maxSize;

    public PromptHistory(int maxSize = 100)
    {
        _maxSize = maxSize;
    }

    public void Add(string promptType, string[] entry)
    {
        if (!_histories.ContainsKey(promptType))
            _histories[promptType] = new History<string[]>(_maxSize);
        _histories[promptType].Add(entry);
    }

    public string[] Previous(string promptType)
    {
        return _histories.ContainsKey(promptType) 
            ? _histories[promptType].Previous() 
            : null;
    }

    public string[] Next(string promptType)
    {
        return _histories.ContainsKey(promptType) 
            ? _histories[promptType].Next() 
            : null;
    }

    public void Reset(string promptType)
    {
        if (_histories.ContainsKey(promptType))
            _histories[promptType].Reset();
    }

    public void ResetAll()
    {
        foreach (var history in _histories.Values)
            history.Reset();
    }

    public List<string[]> GetAll(string promptType)
    {
        return _histories.ContainsKey(promptType) 
            ? _histories[promptType].GetAll() 
            : new List<string[]>();
    }

    public void Clear(string promptType)
    {
        if (_histories.ContainsKey(promptType))
            _histories[promptType].Clear();
    }

    public void ClearAll()
    {
        _histories.Clear();
    }

    public bool HasHistory(string promptType)
    {
        return _histories.ContainsKey(promptType) && _histories[promptType].Count > 0;
    }

    public int Count(string promptType)
    {
        return _histories.ContainsKey(promptType) 
            ? _histories[promptType].Count 
            : 0;
    }

    public Dictionary<string, int> GetStats()
    {
        var stats = new Dictionary<string, int>();
        foreach (var kvp in _histories)
        {
            stats[kvp.Key] = kvp.Value.Count;
        }
        return stats;
    }

    public void Remove(string promptType)
    {
        if (_histories.ContainsKey(promptType))
            _histories.Remove(promptType);
    }

    public string[] GetLast(string promptType)
    {
        if (!_histories.ContainsKey(promptType) || _histories[promptType].Count == 0)
            return null;
        
        var all = _histories[promptType].GetAll();
        return all[all.Count - 1];
    }

    public string[] GetFirst(string promptType)
    {
        if (!_histories.ContainsKey(promptType) || _histories[promptType].Count == 0)
            return null;
        
        var all = _histories[promptType].GetAll();
        return all[0];
    }
}

public class Notification
{
	public string Message { get; set; }
	public DateTime StartTime { get; set; }
	public int Duration { get; set; }
	public ConsoleColor Color { get; set; }

	public Notification(string message, int duration = 1500, ConsoleColor color = ConsoleColor.Cyan)
	{
		Message = message;
		Duration = duration;
		Color = color;
		StartTime = DateTime.Now;
	}

	public bool IsExpired()
	{
		return (DateTime.Now - StartTime).TotalMilliseconds > Duration;
	}
}

public class NotificationManager
{
	private Queue<Notification> notificationQueue = new Queue<Notification>();
	private Notification currentNotification = null;
	private Timer timer;
	private object lockObject = new object();

	public NotificationManager()
	{
		timer = new Timer(CheckExpired, null, 100, 100);
	}

	public void AddNotification(string message, int duration = 1500, ConsoleColor color = ConsoleColor.Cyan)
	{
		lock (lockObject)
		{
			notificationQueue.Enqueue(new Notification(message, duration, color));
			if (currentNotification == null)
			{
				ShowNextNotification();
			}
		}
	}

	private void CheckExpired(object state)
	{
		lock (lockObject)
		{
			if (currentNotification != null && currentNotification.IsExpired())
			{
				currentNotification = null;
				ClearNotificationArea();
				
				if (notificationQueue.Count > 0)
				{
					ShowNextNotification();
				}
			}
		}
	}

	private void ShowNextNotification()
	{
		if (notificationQueue.Count > 0 && currentNotification == null)
		{
			currentNotification = notificationQueue.Dequeue();
			DrawNotification(currentNotification);
		}
	}

	private void DrawNotification(Notification notification)
	{
		try
		{
			int windowWidth = Console.WindowWidth;
			int windowHeight = Console.WindowHeight;
			
			int x = 2;
			int y = windowHeight - 3;
			int maxWidth = windowWidth - 4;

			var prevBg = Console.BackgroundColor;
			var prevFg = Console.ForegroundColor;

			Console.BackgroundColor = ConsoleColor.DarkGray;
			Console.ForegroundColor = notification.Color;

			string message = notification.Message;
			if (message.Length > maxWidth - 2)
			{
				message = message.Substring(0, maxWidth - 5) + "...";
			}

			Console.SetCursorPosition(x, y);
			Console.Write(new string(' ', maxWidth));
			
			Console.SetCursorPosition(x, y);
			Console.Write($" {message} ");

			Console.BackgroundColor = prevBg;
			Console.ForegroundColor = prevFg;
		}
		catch
		{
		}
	}

	private void ClearNotificationArea()
	{
		try
		{
			int windowWidth = Console.WindowWidth;
			int y = Console.WindowHeight - 3;
			
			Console.SetCursorPosition(2, y);
			Console.Write(new string(' ', windowWidth - 4));
		}
		catch
		{
		}
	}

	public void Redraw()
	{
		lock (lockObject)
		{
			if (currentNotification != null)
			{
				DrawNotification(currentNotification);
			}
		}
	}

	public void Dispose()
	{
		timer?.Dispose();
		ClearNotificationArea();
	}
}


public static class VersionHelper
{
	private static readonly Assembly _assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
	
	public static string GetVersion()
	{
		var version = _assembly?.GetName()?.Version;
		return version?.ToString() ?? "0.0.0.0";
	}
	
	public static string GetInformationalVersion()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
		return attribute?.InformationalVersion ?? GetVersion();
	}
	
	public static string GetFileVersion()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyFileVersionAttribute>();
		return attribute?.Version ?? GetVersion();
	}
	
	public static string GetProductName()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyProductAttribute>();
		return attribute?.Product ?? "Unknown";
	}
	
	public static string GetCompanyName()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyCompanyAttribute>();
		return attribute?.Company ?? "Unknown";
	}
	
	public static string GetDescription()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyDescriptionAttribute>();
		return attribute?.Description ?? "No description";
	}
	
	public static string GetCopyright()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyCopyrightAttribute>();
		return attribute?.Copyright ?? "Unknown";
	}
	
	public static string GetTitle()
	{
		var attribute = _assembly?.GetCustomAttribute<AssemblyTitleAttribute>();
		return attribute?.Title ?? "Unknown";
	}
	
	// FIX: Added 'public' here
	public static string GetFullVersion()
	{
		return GetInformationalVersion();
	}
	
	public static string GetVersionNumber()
	{
		var full = GetInformationalVersion();
		var dashIndex = full.IndexOf('-');
		return dashIndex > 0 ? full.Substring(0, dashIndex) : full;
	}
	
	public static string GetVersionTag()
	{
		var full = GetInformationalVersion();
		var dashIndex = full.IndexOf('-');
		if (dashIndex > 0 && dashIndex < full.Length - 1)
			return full.Substring(dashIndex + 1);
		return "stable";
	}
	
	public static string GetBuildMetadata()
	{
		var full = GetInformationalVersion();
		var plusIndex = full.IndexOf('+');
		return plusIndex > 0 ? full.Substring(plusIndex + 1) : "";
	}
	
	public static bool IsPreRelease()
	{
		var tag = GetVersionTag();
		return tag != "stable" && tag != "release" && tag != "production" && tag != "final";
	}
	
	public static int GetMajorVersion()
	{
		var version = _assembly?.GetName()?.Version;
		return version?.Major ?? 0;
	}
	
	public static int GetMinorVersion()
	{
		var version = _assembly?.GetName()?.Version;
		return version?.Minor ?? 0;
	}
	
	public static int GetBuildNumber()
	{
		var version = _assembly?.GetName()?.Version;
		return version?.Build ?? 0;
	}
	
	public static int GetRevisionNumber()
	{
		var version = _assembly?.GetName()?.Version;
		return version?.Revision ?? 0;
	}
	
	public static string GetFullInfo()
	{
		return $"{GetProductName()} v{GetFullVersion()} by {GetCompanyName()}";
	}
	
	public static string GetShortInfo()
	{
		return $"{GetProductName()} {GetFullVersion()}";
	}
	
	public static string GetVersionDisplay()
	{
		var tag = GetVersionTag();
		var version = GetVersionNumber();
		
		if (tag != "stable" && tag != "release" && tag != "production")
			return $"{version}-{tag}";
		
		return version;
	}
	
	public static void PrintVersionInfo()
	{
		Console.WriteLine("=".PadRight(50, '='));
		Console.WriteLine($"Product:          {GetProductName()}");
		Console.WriteLine($"Version:          {GetVersion()}");
		Console.WriteLine($"Full Version:     {GetFullVersion()}");
		Console.WriteLine($"Version Number:   {GetVersionNumber()}");
		Console.WriteLine($"Version Tag:      {GetVersionTag()}");
		Console.WriteLine($"Build Metadata:   {GetBuildMetadata()}");
		Console.WriteLine($"Pre-release:      {IsPreRelease()}");
		Console.WriteLine($"File Version:     {GetFileVersion()}");
		Console.WriteLine($"Company:          {GetCompanyName()}");
		Console.WriteLine($"Copyright:        {GetCopyright()}");
		Console.WriteLine($"Description:      {GetDescription()}");
		Console.WriteLine("=".PadRight(50, '='));
	}
	
	public static string GetStatusBarString()
	{
		var tag = GetVersionTag();
		var symbol = IsPreRelease() ? "🔨" : "✅";
		return $"{GetProductName()} {GetVersionDisplay()} {symbol}";
	}
}

public static class OSDetector
{
	public static bool IsWindows() => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
	public static bool IsMacOS() => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
	public static bool IsLinux() => RuntimeInformation.IsOSPlatform(OSPlatform.Linux);
	
	public static string GetOSName()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return "Windows";
		if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
			return "macOS";
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			return "Linux";
		return "Unknown";
	}
	
	public static string GetOSDescription() => RuntimeInformation.OSDescription;
}


public class LeoCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;
	private int _statusOffset;
	private bool _drawInfo;
	private bool _drawHelp;
	private List<Command> _subCommands = new List<Command>();

	public LeoCommand(State state, NotificationManager notificationManager, 
					  ref int statusOffset, ref bool drawInfo, ref bool drawHelp) 
		: base("leo")
	{
		_state = state;
		_notificationManager = notificationManager;
		_statusOffset = statusOffset;
		_drawInfo = drawInfo;
		_drawHelp = drawHelp;

		Description = "Leo file explorer commands";
		Usage = "command [args]";

		var helpCommand = new HelpCommand(state, notificationManager, this);
		RegisterSubCommand(helpCommand);
		
		RegisterSubCommand(new ConfigCommand(state, notificationManager));
		RegisterSubCommand(new DebugCommand(state, notificationManager));
		RegisterSubCommand(new SortCommand(state, notificationManager));
		RegisterSubCommand(new FilterCommand(state, notificationManager));
		RegisterSubCommand(new GotoCommand(state, notificationManager));
		RegisterSubCommand(new MkdirCommand(state, notificationManager));
		RegisterSubCommand(new DeleteCommand(state, notificationManager));
		RegisterSubCommand(new PathCommand(state, notificationManager));
		RegisterSubCommand(new QuitCommand(state, notificationManager));
		RegisterSubCommand(new CopyPathCommand(state, notificationManager));
	}

	public void RegisterSubCommand(Command command)
	{
		base.RegisterSubCommand(command);
		_subCommands.Add(command);
	}

	public List<Command> GetSubCommands() => _subCommands;

	public Command FindSubCommand(string name)
	{
		return _subCommands.FirstOrDefault(c => 
			string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		return CommandResult.Ok(BuildHelp());
	}
}


public class ConfigCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public ConfigCommand(State state, NotificationManager notificationManager) 
		: base("config")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "View and modify configuration settings";
		Usage = "config [show|set <key> <value>|reset|list]";
		ArgCollectionType = ArgCollectionType.Any;
		ArgCount = 0;
		AddOption("--show", "-s", "Show all configuration");
		AddOption("--set", "-S", "Set a configuration value (usage: --set key=value)");
		AddOption("--reset", "-r", "Reset configuration to defaults");
		AddOption("--list", "-l", "List all configuration keys");
		AddOption("--get", "-g", "Get a specific configuration value (usage: --get key)");
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		var config = Config.Instance;
		
		if (args.Length == 0)
		{
			ShowConfig(config);
			Helpers.AnyKeyToContinue();
			Console.Clear();
			return CommandResult.Ok();
		}

		string subCommand = args[0].ToLower();
		
		switch (subCommand)
		{
			case "show":
			case "list":
				ShowConfig(config);
				Helpers.AnyKeyToContinue();
				Console.Clear();
				return CommandResult.Ok();

			case "set":
				if (args.Length < 3)
				{
					_notificationManager.AddNotification("Usage: config set <key> <value>", 2000, ConsoleColor.Yellow);
					return CommandResult.Error("Missing key or value");
				}
				return SetConfigValue(config, args[1], string.Join(" ", args.Skip(2)));

			case "get":
				if (args.Length < 2)
				{
					_notificationManager.AddNotification("Usage: config get <key>", 2000, ConsoleColor.Yellow);
					return CommandResult.Error("Missing key");
				}
				return GetConfigValue(config, args[1]);

			case "reset":
				return ResetConfig(config);

			default:
				if (args[0].Contains('='))
				{
					var parts = args[0].Split('=');
					if (parts.Length == 2)
						return SetConfigValue(config, parts[0].Trim(), parts[1].Trim());
				}
				_notificationManager.AddNotification($"Unknown subcommand: {subCommand}", 2000, ConsoleColor.Red);
				return CommandResult.Error($"Unknown subcommand: {subCommand}");
		}
	}

	private void ShowConfig(Config config)
	{
		Console.Clear();
		Console.WriteLine("=== Leo Configuration ===");
		Console.WriteLine($"\nConfig Path: {GetConfigPath()}\n");
		
		foreach (var prop in typeof(Config).GetProperties(BindingFlags.Public | BindingFlags.Instance))
		{
			var value = prop.GetValue(config);
			if (value != null)
			{
				Console.WriteLine($"{prop.Name}:");
				ShowNestedProperties(value, "  ");
				Console.WriteLine();
			}
		}
		
		Console.WriteLine("---\nTo change: config set <key> <value>");
		Console.WriteLine("Example: config set General.ShowFirstTimeMessage false");
	}

	private void ShowNestedProperties(object obj, string indent)
	{
		if (obj == null) return;
		
		foreach (var prop in obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
		{
			var value = prop.GetValue(obj);
			if (value is bool || value is int || value is string || value is Enum)
				Console.WriteLine($"{indent}{prop.Name}: {value ?? "null"}");
			else if (value != null)
			{
				Console.WriteLine($"{indent}{prop.Name}:");
				ShowNestedProperties(value, indent + "  ");
			}
		}
	}

	private CommandResult SetConfigValue(Config config, string key, string value)
	{
		try
		{
			var parts = key.Split('.');
			object target = config;
			
			for (int i = 0; i < parts.Length - 1; i++)
			{
				var prop = target.GetType().GetProperty(parts[i]);
				if (prop == null) throw new Exception($"Property not found: {parts[i]}");
				target = prop.GetValue(target);
				if (target == null) throw new Exception($"Target is null: {parts[i]}");
			}

			var targetProp = target.GetType().GetProperty(parts[^1]);
			if (targetProp == null) throw new Exception($"Property not found: {parts[^1]}");

			object convertedValue;
			var propType = targetProp.PropertyType;
			
			if (propType == typeof(bool)) convertedValue = bool.Parse(value);
			else if (propType == typeof(int)) convertedValue = int.Parse(value);
			else if (propType == typeof(string)) convertedValue = value;
			else if (propType.IsEnum) convertedValue = Enum.Parse(propType, value, true);
			else throw new Exception($"Unsupported type: {propType.Name}");

			targetProp.SetValue(target, convertedValue);
			config.Save();
			_notificationManager.AddNotification($"Set {key} = {value}", 1500, ConsoleColor.Green);
			return CommandResult.Ok($"Set {key} = {value}");
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Error: {ex.Message}");
		}
	}

	private CommandResult GetConfigValue(Config config, string key)
	{
		try
		{
			var parts = key.Split('.');
			object target = config;
			
			for (int i = 0; i < parts.Length - 1; i++)
			{
				var prop = target.GetType().GetProperty(parts[i]);
				if (prop == null) throw new Exception($"Property not found: {parts[i]}");
				target = prop.GetValue(target);
				if (target == null) throw new Exception($"Target is null: {parts[i]}");
			}

			var targetProp = target.GetType().GetProperty(parts[^1]);
			if (targetProp == null) throw new Exception($"Property not found: {parts[^1]}");

			var value = targetProp.GetValue(target);
			_notificationManager.AddNotification($"{key} = {value ?? "null"}", 2000, ConsoleColor.Cyan);
			return CommandResult.Ok($"{key} = {value ?? "null"}");
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Error: {ex.Message}");
		}
	}

	private CommandResult ResetConfig(Config config)
	{
		_notificationManager.AddNotification("Reset config? (y/n)", 3000, ConsoleColor.Yellow);
		if (Console.ReadKey(true).KeyChar != 'y' && Console.ReadKey(true).KeyChar != 'Y')
		{
			_notificationManager.AddNotification("Cancelled", 1000, ConsoleColor.Cyan);
			return CommandResult.Ok("Cancelled");
		}

		try
		{
			var newConfig = new Config();
			foreach (var prop in typeof(Config).GetProperties(BindingFlags.Public | BindingFlags.Instance))
				prop.SetValue(config, prop.GetValue(newConfig));
			config.Save();
			_notificationManager.AddNotification("Configuration reset to defaults", 1500, ConsoleColor.Green);
			return CommandResult.Ok("Configuration reset");
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Error: {ex.Message}");
		}
	}

	private string GetConfigPath() => 
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Leo", "config.json");
}

public class HelpCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;
	private LeoCommand _leoCommand;

	public HelpCommand(State state, NotificationManager notificationManager, LeoCommand leoCommand) 
		: base("help")
	{
		_state = state;
		_notificationManager = notificationManager;
		_leoCommand = leoCommand;
		Description = "Get help for a command";
		Usage = "help [command]";
		ArgCollectionType = ArgCollectionType.Any;
		ArgCount = 0;
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		Console.Clear();
		Console.SetCursorPosition(0, 0);

		if (args.Length == 0)
		{
			ShowGeneralHelp();
			Helpers.AnyKeyToContinue();
			Console.Clear();
			return CommandResult.Ok();
		}

		string commandName = args[0].ToLower();
		
		var subCommand = _leoCommand.FindSubCommand(commandName);
		if (subCommand == null)
		{
			_notificationManager.AddNotification($"Command '{commandName}' not found", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Command '{commandName}' not found");
		}

		ShowCommandHelp(subCommand);
		Helpers.AnyKeyToContinue();
		Console.Clear();
		return CommandResult.Ok();
	}

	private void ShowGeneralHelp()
	{
		Console.WriteLine("leo command help");
		Console.WriteLine();
		Console.WriteLine("Available Commands:");
		Console.WriteLine();

		Console.WriteLine(_leoCommand.BuildHelp());
	}

	private void ShowCommandHelp(Command command)
	{
		Console.WriteLine($"=== Help: {command.Name} ===");
		Console.WriteLine();
		Console.WriteLine($"Description: {command.Description ?? "No description"}");
		Console.WriteLine($"Usage: {command.Usage ?? command.Name}");
		Console.WriteLine();
		
		var optionsField = typeof(Command).GetField("_options", 
			BindingFlags.NonPublic | BindingFlags.Instance);
		
		if (optionsField != null)
		{
			var options = optionsField.GetValue(command) as Dictionary<string, Option>;
			if (options != null && options.Count > 0)
			{
				Console.WriteLine("Options:");
				foreach (var opt in options.Values)
				{
					string optionStr = $"  {opt.LongName}";
					if (!string.IsNullOrEmpty(opt.ShortName))
						optionStr += $", {opt.ShortName}";
					
					if (!string.IsNullOrEmpty(opt.Description))
						optionStr += $"  - {opt.Description}";
					
					Console.WriteLine(optionStr);
				}
				Console.WriteLine();
			}
		}
		
		Console.WriteLine($"Arg Collection: {command.ArgCollectionType}");
		
		if (command.ArgCount > 0)
			Console.WriteLine($"Expected Arguments: {command.ArgCount}");
		
		Console.WriteLine();
		Console.WriteLine("Type 'help' for general help.");
	}
}

public class DebugCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public DebugCommand(State state, NotificationManager notificationManager) 
		: base("debug")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Get Debug Information About Leo";
		Usage = "debug <args>";
		ArgCollectionType = ArgCollectionType.Any;
		ArgCount = 1;
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		Console.Clear();
		Console.WriteLine("leo");
		Console.WriteLine(new String('─', Console.WindowWidth));
		Console.WriteLine("\nVersion Information\n");
		VersionHelper.PrintVersionInfo();
		Console.WriteLine("You are important!\n");
		Helpers.AnyKeyToContinue();
		return CommandResult.Ok();
	}
}
public class SortCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public SortCommand(State state, NotificationManager notificationManager) 
		: base("sort-by")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Sort files by specified criteria";
		Usage = "sort-by <criteria> [--reverse]";
		ArgCollectionType = ArgCollectionType.Minimum;
		ArgCount = 1;
		AddOption("--reverse", "-r", "Reverse sort order");
		AddOption("--desc", "-d", "Sort descending");
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (args.Length == 0)
		{
			_notificationManager.AddNotification("Usage: sort-by <name|size|date|type|random|none> [--reverse]", 2000, ConsoleColor.Yellow);
			return CommandResult.Error("Sort criteria required");
		}

		string criteria = args[0].ToLower();
		bool reverse = HasOption("--reverse", "-r") || HasOption("--desc", "-d");
		string sortMessage = "";

		try
		{
			_state.SetSortCriteria(criteria, reverse);
			sortMessage = $"Sorted by {criteria}{(reverse ? " (reverse)" : "")}";
			_notificationManager.AddNotification($"📊 {sortMessage}", 1500, ConsoleColor.Green);

			return CommandResult.Ok(sortMessage);
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Sort error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Sort error: {ex.Message}");
		}
	}
}

public class FilterCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public FilterCommand(State state, NotificationManager notificationManager) 
		: base("filter")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Filter files by pattern";
		Usage = "filter <pattern>";
		ArgCollectionType = ArgCollectionType.Minimum;
		ArgCount = 1;
		AddOption("--clear", "-c", "Clear filter");
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (HasOption("--clear", "-c"))
		{
			_state.ClearFilter();
			_notificationManager.AddNotification("Filter cleared", 1000, ConsoleColor.Cyan);
			return CommandResult.Ok("Filter cleared");
		}

		if (args.Length == 0)
		{
			_notificationManager.AddNotification($"Current filter: {_state.FilterPattern}", 1500, ConsoleColor.Cyan);
			return CommandResult.Ok(_state.FilterPattern);
		}

		string pattern = string.Join(" ", args);
		_state.SetFilter(pattern);
		_notificationManager.AddNotification($"Filter: {pattern}", 1500, ConsoleColor.Green);
		return CommandResult.Ok($"Filter set to: {pattern}");
	}
}

public class GotoCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public GotoCommand(State state, NotificationManager notificationManager) 
		: base("goto")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Navigate to a directory";
		Usage = "goto <path>";
		ArgCollectionType = ArgCollectionType.Exact;
		ArgCount = 1;
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (args.Length == 0)
			return CommandResult.Error("Path required");

		string target = args[0];
		
		// Handle special paths
		if (target == ".." || target == "parent")
		{
			_state.DirectoryGoUp();
			return CommandResult.Ok("Moved to parent directory");
		}
		
		if (target == "~" || target == "$home")
		{
			string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
			if (Directory.Exists(home))
			{
				_state.SetCurrentPath(home);
				return CommandResult.Ok($"Moved to home: {home}");
			}
		}

		if (target == "$desktop")
		{
			string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			if (Directory.Exists(desktop))
			{
				_state.SetCurrentPath(desktop);
				return CommandResult.Ok($"Moved to desktop: {desktop}");
			}
		}

		if (!Directory.Exists(target))
		{
			string fullPath = Path.Combine(_state.CurrentPath, target);
			if (Directory.Exists(fullPath))
				target = fullPath;
			else
			{
				_notificationManager.AddNotification($"Directory not found: {target}", 2000, ConsoleColor.Red);
				return CommandResult.Error($"Directory not found: {target}");
			}
		}

		_state.SetCurrentPath(target);
		return CommandResult.Ok($"Moved to: {target}");
	}
}

public class MkdirCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public MkdirCommand(State state, NotificationManager notificationManager) 
		: base("mkdir")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Create a new directory";
		Usage = "mkdir <name>";
		ArgCollectionType = ArgCollectionType.Exact;
		ArgCount = 1;
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (args.Length == 0)
			return CommandResult.Error("Directory name required");

		string dirName = args[0];
		string fullPath = Path.Combine(_state.CurrentPath, dirName);

		try
		{
			Directory.CreateDirectory(fullPath);
			_notificationManager.AddNotification($"Created: {dirName}", 1500, ConsoleColor.Green);
			return CommandResult.Ok($"Directory created: {dirName}");
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Failed to create directory: {ex.Message}");
		}
	}
}

public class DeleteCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public DeleteCommand(State state, NotificationManager notificationManager) 
		: base("delete")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Delete a file or directory";
		Usage = "delete <name>";
		ArgCollectionType = ArgCollectionType.Exact;
		ArgCount = 1;
		AddOption("--force", "-f", "Force delete without confirmation");
		AddOption("--recursive", "-r", "Delete directory recursively");
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (args.Length == 0)
			return CommandResult.Error("Name required");

		string name = args[0];
		string fullPath = Path.Combine(_state.CurrentPath, name);
		bool force = HasOption("--force", "-f");
		bool recursive = HasOption("--recursive", "-r");

		if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
		{
			_notificationManager.AddNotification($"Not found: {name}", 1500, ConsoleColor.Red);
			return CommandResult.Error($"Not found: {name}");
		}

		if (!force)
		{
			_notificationManager.AddNotification($"Delete {name}? (y/n)", 3000, ConsoleColor.Yellow);
			var key = Console.ReadKey(true);
			if (key.KeyChar != 'y' && key.KeyChar != 'Y')
			{
				_notificationManager.AddNotification("Cancelled", 1000, ConsoleColor.Cyan);
				return CommandResult.Ok("Cancelled");
			}
		}

		try
		{
			if (File.Exists(fullPath))
			{
				File.Delete(fullPath);
				_notificationManager.AddNotification($"Deleted file: {name}", 1500, ConsoleColor.Green);
			}
			else if (Directory.Exists(fullPath))
			{
				Directory.Delete(fullPath, recursive);
				_notificationManager.AddNotification($"Deleted directory: {name}", 1500, ConsoleColor.Green);
			}
			return CommandResult.Ok($"Deleted: {name}");
		}
		catch (Exception ex)
		{
			_notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Failed to delete: {ex.Message}");
		}
	}
}

public class PathCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public PathCommand(State state, NotificationManager notificationManager) 
		: base("path")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Change current directory";
		Usage = "path <directory>";
		ArgCollectionType = ArgCollectionType.Any;
		ArgCount = 0;
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		if (args.Length == 0)
		{
			_notificationManager.AddNotification($"Current path: {_state.CurrentPath}", 1500, ConsoleColor.Cyan);
			return CommandResult.Ok(_state.CurrentPath);
		}

		string newPath = string.Join(" ", args);
		
		if (Directory.Exists(newPath))
		{
			_state.SetCurrentPath(newPath);
			return CommandResult.Ok($"Changed to: {newPath}");
		}
		else
		{
			_notificationManager.AddNotification($"Directory not found: {newPath}", 2000, ConsoleColor.Red);
			return CommandResult.Error($"Directory not found: {newPath}");
		}
	}
}

public class QuitCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public QuitCommand(State state, NotificationManager notificationManager) 
		: base("quit")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Exit the application";
		Usage = "quit";
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		_notificationManager.AddNotification("Goodbye!", 1000, ConsoleColor.Green);
		_state.Running = false;
		return CommandResult.Ok("Exiting...");
	}
}

public class CopyPathCommand : Command
{
	private State _state;
	private NotificationManager _notificationManager;

	public CopyPathCommand(State state, NotificationManager notificationManager) 
		: base("copy-path")
	{
		_state = state;
		_notificationManager = notificationManager;
		Description = "Copy current item path to clipboard";
		Usage = "copy-path";
		AddOption("--absolute", "-a", "Copy absolute path");
	}

	protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
	{
		string selectedPath = _state.GetCurrentSelection();
		if (string.IsNullOrEmpty(selectedPath))
		{
			_notificationManager.AddNotification("No item selected!", 1500, ConsoleColor.Red);
			return CommandResult.Error("No item selected");
		}

		bool absolute = HasOption("--absolute", "-a");
		string pathToCopy = absolute ? selectedPath : Path.GetFileName(selectedPath);

		Program.CopyToClipboard(pathToCopy);
		_notificationManager.AddNotification($"Copied: {pathToCopy}", 1500, ConsoleColor.Green);
		return CommandResult.Ok($"Copied: {pathToCopy}");
	}
}

public class Config
{
	private static Config _instance;
	private static readonly object _lock = new();
	private static string _configPath;

	public GeneralSettings General { get; set; } = new();

	public static Config Instance
	{
		get
		{
			if (_instance == null)
			{
				lock (_lock)
				{
					if (_instance == null)
					{
						_configPath = Path.Combine(
							Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
							"Leo",
							"config.json"
						);
						_instance = Load();
					}
				}
			}
			return _instance;
		}
	}

	private static Config Load()
	{
		try
		{
			if (File.Exists(_configPath))
			{
				var json = File.ReadAllText(_configPath);
				return JsonSerializer.Deserialize<Config>(json) ?? new Config();
			}
		}
		catch { /* if fail use defaults */ }
		
		var config = new Config();
		config.Save();
		return config;
	}

	public void Save()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_configPath));
			var options = new JsonSerializerOptions { WriteIndented = true };
			var json = JsonSerializer.Serialize(this, options);
			File.WriteAllText(_configPath, json);
		}
		catch { /* use  defaults*/ }
	}

	public T Get<T>(Func<Config, T> selector) => selector(this);
	public void Update(Action<Config> action) { action(this); Save(); }
}


public class GeneralSettings
{
	public bool ShowFirstTimeMessage { get; set; } = true;
}



public class Program
{
	// Windows API for clipboard operations
	[DllImport("user32.dll")]
	static extern bool OpenClipboard(IntPtr hWndNewOwner);

	[DllImport("user32.dll")]
	static extern bool CloseClipboard();

	[DllImport("user32.dll")]
	static extern bool EmptyClipboard();

	[DllImport("user32.dll")]
	static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

	[DllImport("kernel32.dll")]
	static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

	[DllImport("kernel32.dll")]
	static extern IntPtr GlobalLock(IntPtr hMem);

	[DllImport("kernel32.dll")]
	static extern bool GlobalUnlock(IntPtr hMem);

	[DllImport("kernel32.dll")]
	static extern IntPtr GlobalFree(IntPtr hMem);

	const uint CF_TEXT = 1;
	const uint GMEM_MOVEABLE = 0x0002;

	static State state;
	static int statusOffset = 0;
	static bool drawInfo = false;
	static bool drawHelp = false;
	static NotificationManager notificationManager;
	static int scrollOffset = 0;

	public static void CopyToClipboard(string text)
	{
		if (!OSDetector.IsWindows())
		{
			notificationManager.AddNotification($"Clipboard currently does not support {OSDetector.GetOSName()}", 3000, ConsoleColor.Red);
			return;
		}

		if (string.IsNullOrEmpty(text)) return;

		try
		{
			if (!OpenClipboard(IntPtr.Zero))
			{
				throw new Exception("Failed to open clipboard");
			}

			try
			{
				if (!EmptyClipboard())
				{
					throw new Exception("Failed to empty clipboard");
				}

				byte[] bytes = Encoding.ASCII.GetBytes(text + "\0");
				int size = bytes.Length;

				IntPtr hGlobal = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)size);
				if (hGlobal == IntPtr.Zero)
				{
					throw new Exception("Failed to allocate global memory");
				}

				try
				{
					IntPtr pGlobal = GlobalLock(hGlobal);
					if (pGlobal == IntPtr.Zero)
					{
						throw new Exception("Failed to lock global memory");
					}

					try
					{
						Marshal.Copy(bytes, 0, pGlobal, size);
					}
					finally
					{
						GlobalUnlock(hGlobal);
					}

					if (SetClipboardData(CF_TEXT, hGlobal) == IntPtr.Zero)
					{
						throw new Exception("Failed to set clipboard data");
					}
				}
				catch
				{
					GlobalFree(hGlobal);
					throw;
				}
			}
			finally
			{
				CloseClipboard();
			}
		}
		catch (Exception ex)
		{
			notificationManager.AddNotification($"Clipboard error: {ex.Message}", 3000, ConsoleColor.Red);
		}
	}

	static void DrawBox(int x, int y, int width, int height)
	{
		if (x < 0) x = 0;
		if (y < 0) y = 0;

		width = Math.Max(2, width);
		height = Math.Max(2, height);
		int maxWidthByBuffer = Math.Max(2, Console.BufferWidth - x);
		int maxHeightByBuffer = Math.Max(2, Console.BufferHeight - y);

		int maxWidthByWindow = Math.Max(2, Console.WindowWidth - x);
		int maxHeightByWindow = Math.Max(2, Console.WindowHeight - y);

		int maxWidth = Math.Min(maxWidthByBuffer, maxWidthByWindow);
		int maxHeight = Math.Min(maxHeightByBuffer, maxHeightByWindow);

		width = Math.Min(width, maxWidth);
		height = Math.Min(height, maxHeight);

		if (width < 2 || height < 2) return;

		if (x > Console.BufferWidth - 1) return;
		if (y > Console.BufferHeight - 1) return;
		if (y + height - 1 > Console.BufferHeight - 1) height = Console.BufferHeight - y;

		Console.SetCursorPosition(x, y);
		Console.Write("┌" + new string('─', width - 2) + "┐");
		for (int i = 1; i < height - 1; i++)
		{
			int lineY = y + i;
			if (lineY > Console.BufferHeight - 1) break;
			Console.SetCursorPosition(x, lineY);
			Console.Write("│" + new string(' ', width - 2) + "│");
		}
		int bottomY = y + height - 1;
		if (bottomY <= Console.BufferHeight - 1)
		{
			Console.SetCursorPosition(x, bottomY);
			Console.Write("└" + new string('─', width - 2) + "┘");
		}
	}

	static void DrawMessageBoxMultiLined(String title, String message)
	{
		if (message == null) message = "";
		message = message.Replace("\r", "");

		int consoleWidth = Console.WindowWidth;
		int consoleHeight = Console.WindowHeight;

		var inputLines = message.Split('\n');
		int longestInputLine = inputLines.Length > 0 ? inputLines.Max(l => l.Length) : 0;
		int contentWidth = Math.Max(20, Math.Min(consoleWidth - 6, Math.Max(longestInputLine, title?.Length ?? 0)));

		var lines = new List<string>();
		foreach (var ln in inputLines)
		{
			if (string.IsNullOrEmpty(ln))
			{
				lines.Add(string.Empty);
				continue;
			}
			string remaining = ln;
			while (remaining.Length > contentWidth)
			{
				lines.Add(remaining.Substring(0, contentWidth));
				remaining = remaining.Substring(contentWidth);
			}
			lines.Add(remaining);
		}

		int boxInnerHeight = lines.Count;
		int boxHeight = Math.Min(consoleHeight - 2, boxInnerHeight + 4);
		int boxWidth = Math.Min(consoleWidth - 2, contentWidth + 4);

		int availableLines = boxHeight - 4;
		if (lines.Count > availableLines)
		{
			lines = lines.Take(availableLines).ToList();
			if (availableLines > 0)
			{
				var last = lines[availableLines - 1];
				if (last.Length > 3)
				{
					lines[availableLines - 1] = last.Substring(0, Math.Max(0, boxWidth - 7)) + "...";
				}
			}
		}

		int x = Math.Max(0, (consoleWidth - boxWidth) / 2);
		int y = Math.Max(0, (consoleHeight - boxHeight) / 2);

		var prevBg = Console.BackgroundColor;
		var prevFg = Console.ForegroundColor;

		DrawBox(x, y, boxWidth, boxHeight);

		string titleToShow = title ?? "";
		if (titleToShow.Length > boxWidth - 4) titleToShow = titleToShow.Substring(0, boxWidth - 7) + "...";
		if (y <= Console.BufferHeight - 1)
		{
			Console.SetCursorPosition(x + 2, y);
			Console.ForegroundColor = ConsoleColor.White;
			Console.BackgroundColor = ConsoleColor.DarkBlue;
			Console.Write(titleToShow.PadRight(boxWidth - 4));
		}

		int startY = y + 2;
		for (int i = 0; i < lines.Count; i++)
		{
			int lineY = startY + i;
			if (lineY > Console.BufferHeight - 1) break;
			Console.SetCursorPosition(x + 2, lineY);
			string line = lines[i] ?? "";
			if (line.Length > boxWidth - 4) line = line.Substring(0, boxWidth - 4);
			Console.Write(line.PadRight(boxWidth - 4));
		}

		string prompt = "(Press any key to continue)";
		if (prompt.Length > boxWidth - 4) prompt = prompt.Substring(0, boxWidth - 7) + "...";
		int promptY = y + boxHeight - 2;
		if (promptY <= Console.BufferHeight - 1)
		{
			Console.SetCursorPosition(x + 2, promptY);
			Console.Write(prompt.PadRight(boxWidth - 4));
		}

		Console.ReadKey(true);
		Console.BackgroundColor = prevBg;
		Console.ForegroundColor = prevFg;
	}

	static string ReadStatusLine(string prompt, string initial = "", string historyType = "default")
	{
		int windowWidth = Console.WindowWidth;
		int windowHeight = Console.WindowHeight;
		int x = 2;
		int y = windowHeight - 1;
		int contentWidth = Math.Max(10, windowWidth - 4);
		int inputStart = x + prompt.Length;
		var buffer = new StringBuilder(initial ?? "");
		int pos = buffer.Length;

		bool prevCursor = Console.CursorVisible;
		var prevBg = Console.BackgroundColor;
		var prevFg = Console.ForegroundColor;

		Console.CursorVisible = true;
		Console.BackgroundColor = ConsoleColor.DarkBlue;
		Console.ForegroundColor = ConsoleColor.White;

		void Render()
		{
			if (y > Console.BufferHeight - 1) return;

			Console.SetCursorPosition(x, y);
			Console.Write(new string(' ', contentWidth));

			Console.SetCursorPosition(x, y);
			string promptToShow = prompt;
			if (promptToShow.Length > contentWidth - 1) promptToShow = promptToShow.Substring(0, contentWidth - 1);
			Console.Write(promptToShow);

			int maxInputLen = contentWidth - promptToShow.Length;
			string input = buffer.ToString();
			string visible;
			int visiblePos;
			if (input.Length <= maxInputLen)
			{
				visible = input;
				visiblePos = pos;
			}
			else
			{
				int start = Math.Max(0, Math.Min(pos - maxInputLen + 1, input.Length - maxInputLen));
				visible = input.Substring(start, maxInputLen);
				visiblePos = pos - start;
				if (start > 0 && maxInputLen > 1) visible = "…" + visible.Substring(1);
			}

			Console.SetCursorPosition(inputStart, y);
			if (visible.Length > maxInputLen) visible = visible.Substring(0, maxInputLen);
			Console.Write(visible.PadRight(maxInputLen));

			int cursorX = inputStart + Math.Max(0, Math.Min(visiblePos, maxInputLen));
			Console.SetCursorPosition(cursorX, y);
		}

		Render();

		while (true)
		{
			var key = Console.ReadKey(true);

			if (key.Key == ConsoleKey.Enter)
			{
				var result = buffer.ToString();
				if (!string.IsNullOrEmpty(result))
				{
					var args = ArgParser.ParseArgs(result);
					state.history.Add(historyType, args);
				}
				
				Console.BackgroundColor = prevBg;
				Console.ForegroundColor = prevFg;
				Console.CursorVisible = prevCursor;
				Console.SetCursorPosition(0, y);
				return result;
			}
			
			if (key.Key == ConsoleKey.Escape)
			{
				Console.BackgroundColor = prevBg;
				Console.ForegroundColor = prevFg;
				Console.CursorVisible = prevCursor;
				Console.SetCursorPosition(0, y);
				return null;
			}
			
			if (key.Key == ConsoleKey.K && key.Modifiers.HasFlag(ConsoleModifiers.Control))
			{
				buffer.Clear();
				pos = 0;
				Render();
				continue;
			}

			if (key.Key == ConsoleKey.UpArrow)
			{
				var prev = state.history.Previous(historyType);
				if (prev != null)
				{
					buffer.Clear();
					buffer.Append(string.Join(" ", prev));
					pos = buffer.Length;
					Render();
				}
				continue;
			}

			if (key.Key == ConsoleKey.DownArrow)
			{
				var next = state.history.Next(historyType);
				if (next != null)
				{
					buffer.Clear();
					buffer.Append(string.Join(" ", next));
					pos = buffer.Length;
					Render();
				}
				else
				{
					buffer.Clear();
					pos = 0;
					Render();
				}
				continue;
			}

			switch (key.Key)
			{
				case ConsoleKey.LeftArrow:
					if (pos > 0) pos--;
					break;
				case ConsoleKey.RightArrow:
					if (pos < buffer.Length) pos++;
					break;
				case ConsoleKey.Home:
					pos = 0;
					break;
				case ConsoleKey.End:
					pos = buffer.Length;
					break;
				case ConsoleKey.Backspace:
					if (pos > 0)
					{
						buffer.Remove(pos - 1, 1);
						pos--;
					}
					break;
				case ConsoleKey.Delete:
					if (pos < buffer.Length)
					{
						buffer.Remove(pos, 1);
					}
					break;
				default:
					char c = key.KeyChar;
					if (!char.IsControl(c))
					{
						buffer.Insert(pos, c);
						pos++;
					}
					break;
			}

			Render();
		}
	}

	static void DrawStatusLine(string status, int windowWidth)
	{
		int x = 2;
		int y = Console.WindowHeight - 1;
		int visibleWidth = Math.Max(1, windowWidth - 4);

		if (statusOffset < 0) statusOffset = 0;
		if (statusOffset > Math.Max(0, status.Length - visibleWidth)) statusOffset = Math.Max(0, status.Length - visibleWidth);

		if (y > Console.BufferHeight - 1) return;

		Console.SetCursorPosition(x, y);
		Console.BackgroundColor = ConsoleColor.DarkGray;
		Console.ForegroundColor = ConsoleColor.Black;

		if (status.Length <= visibleWidth)
		{
			Console.Write(status.PadRight(visibleWidth));
		}
		else
		{
			int maxOffset = status.Length - visibleWidth;
			if (statusOffset > maxOffset) statusOffset = maxOffset;

			string visible = status.Substring(statusOffset, Math.Min(visibleWidth, status.Length - statusOffset));

			if (statusOffset > 0 && visibleWidth > 1)
			{
				visible = "…" + visible.Substring(1);
			}

			if (statusOffset < maxOffset && visibleWidth > 1)
			{
				if (visible.Length == visibleWidth)
					visible = visible.Substring(0, visibleWidth - 1) + "›";
				else
					visible = visible.PadRight(visibleWidth - 1) + "›";
			}

			Console.Write(visible.PadRight(visibleWidth));
		}

		Console.BackgroundColor = ConsoleColor.Black;
		Console.ForegroundColor = ConsoleColor.White;
	}

	static void WriteInArea(int x, int y, int width, int height, string text)
	{
		if (string.IsNullOrEmpty(text))
			return;

		List<string> lines = new List<string>();

		foreach (string rawLine in text.Replace("\r", "").Split('\n'))
		{
			string line = rawLine;

			while (line.Length > width)
			{
				lines.Add(line.Substring(0, width));
				line = line.Substring(width);
			}

			lines.Add(line);
		}

		bool truncated = lines.Count > height;

		for (int i = 0; i < Math.Min(lines.Count, height); i++)
		{
			string visible = lines[i];

			if (i == height - 1 && truncated)
			{
				if (width >= 3)
				{
					visible = visible.PadRight(width);
					visible = visible.Substring(0, width - 3) + "...";
				}
			}

			Console.SetCursorPosition(x, y + i);
			Console.Write(visible.PadRight(width));
		}
	}

	// Helper to get sorted entries
	static string[] GetSortedEntries(string[] entries)
	{
		if (string.IsNullOrEmpty(state.SortCriteria) || state.SortCriteria == "none")
			return entries;

		try
		{
			var sorted = entries.ToList();
			
			switch (state.SortCriteria)
			{
				case "name":
				case "filename":
					sorted = entries.OrderBy(Path.GetFileName).ToList();
					break;

				case "size":
					sorted = entries.OrderBy(f => {
						try { return new FileInfo(f).Length; }
						catch { return 0L; }
					}).ToList();
					break;

				case "date":
				case "modified":
				case "time":
					sorted = entries.OrderBy(f => {
						try { return new FileInfo(f).LastWriteTime; }
						catch { return DateTime.MinValue; }
					}).ToList();
					break;

				case "type":
				case "extension":
					sorted = entries.OrderBy(f => {
						try { return Path.GetExtension(f).ToLower(); }
						catch { return ""; }
					}).ToList();
					break;

				case "random":
				case "shuffle":
					var rng = new Random();
					sorted = entries.OrderBy(f => rng.Next()).ToList();
					break;

				default:
					return entries;
			}

			if (state.SortReverse)
				sorted.Reverse();

			if (!string.IsNullOrEmpty(state.FilterPattern))
			{
				sorted = sorted.Where(f => 
					Path.GetFileName(f).Contains(state.FilterPattern, StringComparison.OrdinalIgnoreCase)
				).ToList();
			}

			return sorted.ToArray();
		}
		catch
		{
			return entries;
		}
	}

	// --main
	public static void Main(string[] args)
	{
		state = new State();
		notificationManager = new NotificationManager();
		state.NotificationManager = notificationManager;

		state.CurrentPath = Directory.GetCurrentDirectory();

		Console.TreatControlCAsInput = true;
		Console.Clear();
		Console.CursorVisible = false;

		if (args.Length > 0)
		{
			if (Directory.Exists(args[0]))
			{
				state.CurrentPath = args[0];
			}
			else
			{
				notificationManager.AddNotification("Invalid start path, using current directory", 2000, ConsoleColor.DarkRed);
			}
		}

		var leoCommand = new LeoCommand(state, notificationManager, ref statusOffset, ref drawInfo, ref drawHelp);

		if (state.Config.General.ShowFirstTimeMessage) {
			notificationManager.AddNotification("Welcome! it's your first time using leo :)", 5000, ConsoleColor.Yellow);
			state.Config.General.ShowFirstTimeMessage = false;
		} else {
			notificationManager.AddNotification($"Welcome", 2500, ConsoleColor.Green);
		}

		while (state.Running)
		{
			int windowWidth = Console.WindowWidth;
			int windowHeight = Console.WindowHeight;
			int maxDisplayCount = windowHeight - 2;

			string[] rawEntries;
			try
			{
				rawEntries = Directory.GetFileSystemEntries(state.CurrentPath);
			}
			catch (Exception ex)
			{
				notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
				state.DirectoryGoUp();
				statusOffset = 0;
				continue;
			}

			// apply sorting&filters
			string[] dirContent = GetSortedEntries(rawEntries);

			if (state.SelectedIndex >= dirContent.Length) state.SelectedIndex = Math.Max(0, dirContent.Length - 1);
			if (state.SelectedIndex < 0) state.SelectedIndex = 0;

			DrawBox(0, 0, windowWidth, windowHeight);
			
			// header
			string sortInfo = !string.IsNullOrEmpty(state.SortCriteria) && state.SortCriteria != "none" 
				? $" [sort: {state.SortCriteria}{(state.SortReverse ? "↓" : "↑")}]" 
				: "";
			string filterInfo = !string.IsNullOrEmpty(state.FilterPattern) 
				? $" [filter: {state.FilterPattern}]" 
				: "";
			Console.SetCursorPosition(2, 0);
			Console.Write($" leo - {state.CurrentPath}{sortInfo}{filterInfo} ");

			/** rendering directory content **/
			
			if (state.SelectedIndex < scrollOffset)
				scrollOffset = state.SelectedIndex;
			else if (state.SelectedIndex >= scrollOffset + maxDisplayCount)
				scrollOffset = state.SelectedIndex - maxDisplayCount + 1;

			scrollOffset = Math.Max(0, Math.Min(scrollOffset, Math.Max(0, dirContent.Length - maxDisplayCount)));

			for (int i = 0; i < maxDisplayCount; i++)
			{
				Console.SetCursorPosition(1, i + 1);
				
				int displayIndex = scrollOffset + i;
				
				if (displayIndex < dirContent.Length)
				{
					string fullPath = dirContent[displayIndex];
					string name = Path.GetFileName(fullPath);
					bool isDirectory = Directory.Exists(fullPath);

					string prefix = isDirectory ? "[DIR ] " : "[FILE] ";
					string displayName = prefix + name;

					int maxNameLength = windowWidth - 4;
					if (displayName.Length > maxNameLength)
					{
						displayName = displayName.Substring(0, maxNameLength - 3) + "...";
					}

					string paddedName = displayName.PadRight(windowWidth - 2);

					if (displayIndex == state.SelectedIndex)
					{
						Console.BackgroundColor = ConsoleColor.Cyan;
						Console.ForegroundColor = ConsoleColor.Black;
					}
					else
					{
						Console.BackgroundColor = ConsoleColor.Black;
						Console.ForegroundColor = isDirectory ? ConsoleColor.Yellow : ConsoleColor.White;
					}

					Console.Write(paddedName);
				}
				else
				{
					Console.BackgroundColor = ConsoleColor.Black;
					Console.Write(new string(' ', windowWidth - 2));
				}
			}
			/** end of rendering the directory content **/

			Console.BackgroundColor = ConsoleColor.Black;
			Console.ForegroundColor = ConsoleColor.White;

			// status bar
			string status = $"[O]pen [C]md [Ctrl+C]Copy [:]Cmd  [Q]uit  | {dirContent.Length} items | {state.CurrentPath}";
			DrawStatusLine(status, windowWidth);

			notificationManager.Redraw();

			// EXTRAS - Info box
			if (drawInfo && dirContent.Length > 0)
			{
				string selectedPath = dirContent[state.SelectedIndex];
				FileAttributes attr = File.GetAttributes(selectedPath);
				bool isDirectory = (attr & FileAttributes.Directory) == FileAttributes.Directory;
				
				string info = isDirectory ? "Directory" : "File";
				string name = Path.GetFileName(selectedPath);
				string fullPath = selectedPath;
				string size = "";
				string lastModified = "";
				
				if (!isDirectory)
				{
					try
					{
						FileInfo fileInfo = new FileInfo(selectedPath);
						size = fileInfo.Length.ToString("N0") + " bytes";
						lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
					}
					catch { }
				}
				else
				{
					try
					{
						DirectoryInfo dirInfo = new DirectoryInfo(selectedPath);
						lastModified = dirInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
					}
					catch { }
				}

				StringBuilder infoText = new StringBuilder();
				infoText.AppendLine($"Name: {name}");
				infoText.AppendLine($"Type: {info}");
				if (!string.IsNullOrEmpty(size))
					infoText.AppendLine($"Size: {size}");
				if (!string.IsNullOrEmpty(lastModified))
					infoText.AppendLine($"Modified: {lastModified}");
				infoText.AppendLine($"Path: {fullPath}");

				int boxWidth = Math.Max(30, Math.Min(Console.WindowWidth - 4, 50));
				int boxHeight = Math.Max(8, Math.Min(Console.WindowHeight - 4, 15));
				int boxX = Math.Max(0, (Console.WindowWidth - boxWidth) / 2);
				int boxY = Math.Max(0, (Console.WindowHeight - boxHeight) / 2);

				DrawBox(boxX, boxY, boxWidth, boxHeight);
				
				Console.SetCursorPosition(boxX + 2, boxY + 1);
				Console.ForegroundColor = ConsoleColor.White;
				Console.BackgroundColor = ConsoleColor.DarkBlue;
				Console.Write(" File Information ".PadRight(Math.Max(0, boxWidth - 4)));
				Console.BackgroundColor = ConsoleColor.Black;
				Console.ForegroundColor = ConsoleColor.White;
				
				WriteInArea(boxX + 2, boxY + 3, boxWidth - 4, boxHeight - 5, infoText.ToString());
			}

			// EXTRAS - Help box
			if (drawHelp)
			{
				int boxWidth = Math.Max(40, Math.Min(Console.WindowWidth - 4, 50));
				int boxHeight = Math.Max(12, Math.Min(Console.WindowHeight - 4, 22));
				int boxX = Math.Max(0, (Console.WindowWidth - boxWidth) / 2);
				int boxY = Math.Max(0, (Console.WindowHeight - boxHeight) / 2);

				DrawBox(boxX, boxY, boxWidth, boxHeight);
				
				Console.SetCursorPosition(boxX + 2, boxY + 1);
				Console.ForegroundColor = ConsoleColor.White;
				Console.BackgroundColor = ConsoleColor.DarkBlue;
				Console.Write(" Help ".PadRight(Math.Max(0, boxWidth - 4)));
				Console.BackgroundColor = ConsoleColor.Black;
				Console.ForegroundColor = ConsoleColor.White;

				string helpText = 
					"Key Bindings:\n" +
					"  ↑/↓         : Navigate\n" +
					"  Ctrl+↑/Alt+↑: Go to parent\n" +
					"  Enter       : Open directory\n" +
					"  Backspace   : Go to parent\n" +
					"  O           : Open path\n" +
					"  C           : Run command\n" +
					"  Ctrl+C      : Copy path to clipboard\n" +
					"  S           : Quick sort menu\n" +
					"  R           : Reverse sort\n" +
					"  I           : Toggle info\n" +
					"  F1          : Toggle help\n" +
					"  Q           : Quit\n";

				WriteInArea(boxX + 2, boxY + 3, boxWidth - 4, boxHeight - 5, helpText);
			}

			/***********************************************************************/
			// input
			/***********************************************************************/

			ConsoleKeyInfo key = Console.ReadKey(true);

			if (key.Key == ConsoleKey.OemPeriod && key.Modifiers.HasFlag(ConsoleModifiers.Shift))
			{
				string command = ReadStatusLine(": ", "", "command");
				if (!string.IsNullOrEmpty(command))
				{
					var commandArgs = ArgParser.ParseArgs(command);
					var result = leoCommand.Handle(commandArgs);
					
					if (!result.Success)
					{
						notificationManager.AddNotification($"Error: {result.Message}", 2000, ConsoleColor.Red);
					}
				}
				continue;
			}

  
			if (!key.Modifiers.HasFlag(ConsoleModifiers.Control) && 
				!key.Modifiers.HasFlag(ConsoleModifiers.Alt) &&
				!key.Modifiers.HasFlag(ConsoleModifiers.Shift))
			{
				switch (key.KeyChar)
				{
					case 's':
					case 'S':
						string sortCmd = ReadStatusLine("Sort by (name|size|date|type|random|none): ", "name");
						if (!string.IsNullOrEmpty(sortCmd))
						{
							var result = leoCommand.Handle(new[] { "sort-by", sortCmd });
							if (!result.Success)
							{
								notificationManager.AddNotification($"Error: {result.Message}", 2000, ConsoleColor.Red);
							}
						}
						continue;

					case 'r':
					case 'R':
						// Reverse order
						state.SortReverse = !state.SortReverse;
						state.SortedEntries = null;
						notificationManager.AddNotification($"Reverse: {state.SortReverse}", 1000, ConsoleColor.Cyan);
						continue;

					case '?':
						// Show help
						drawHelp = !drawHelp;
						continue;

					case 'i':
						// Toggle info
						drawInfo = !drawInfo;
						continue;

					case 'q':
						// Quick quit
						state.Running = false;
						continue;
				}
			}

			if (key.Key == ConsoleKey.C && key.Modifiers.HasFlag(ConsoleModifiers.Control))
			{
				string selectedPath = state.GetCurrentSelection();
				if (!string.IsNullOrEmpty(selectedPath))
				{
					CopyToClipboard(selectedPath);
					notificationManager.AddNotification($"Copied Path: {Path.GetFileName(selectedPath)}", 1500, ConsoleColor.Green);
				}
				else
				{
					notificationManager.AddNotification("No item selected!", 1500, ConsoleColor.Red);
				}
				continue;
			}

			switch (key.Key)
			{
				case ConsoleKey.UpArrow:
					if (key.Modifiers.HasFlag(ConsoleModifiers.Control) || key.Modifiers.HasFlag(ConsoleModifiers.Alt))
					{
						state.DirectoryGoUp();
						statusOffset = 0;
						break;
					}

					if (state.SelectedIndex > 0) 
					{
						state.SelectedIndex--;
						if (dirContent.Length > 0)
						{
							string name = Path.GetFileName(dirContent[state.SelectedIndex]);
						}
					}
					break;

				case ConsoleKey.DownArrow:
					if (state.SelectedIndex < dirContent.Length - 1) 
					{
						state.SelectedIndex++;
						if (dirContent.Length > 0)
						{
							string name = Path.GetFileName(dirContent[state.SelectedIndex]);
						}
					}
					break;

				case ConsoleKey.LeftArrow:
					statusOffset = Math.Max(0, statusOffset - 10);
					break;

				case ConsoleKey.RightArrow:
					int visibleWidth = Math.Max(1, windowWidth - 4);
					statusOffset = Math.Min(Math.Max(0, status.Length - visibleWidth), statusOffset + 10);
					break;

				case ConsoleKey.Enter:
					if (dirContent.Length > 0)
					{
						string selectedPath = dirContent[state.SelectedIndex];
						if (Directory.Exists(selectedPath))
						{
							state.CurrentPath = selectedPath;
							state.SelectedIndex = 0;
							state.SortedEntries = null;
							statusOffset = 0;
						}
					}
					break;

				case ConsoleKey.Backspace:
					state.DirectoryGoUp();
					statusOffset = 0;
					break;

				case ConsoleKey.F1:
					drawHelp = !drawHelp;
					break;

				case ConsoleKey.I:
					drawInfo = !drawInfo;
					break;

				case ConsoleKey.Q:
					notificationManager.AddNotification("Goodbye! (If your machine slow you can read this)", 1000, ConsoleColor.Green);
					Thread.Sleep(300);
					state.Running = false;
					break;

				case ConsoleKey.O:
					{
						string openPath = ReadStatusLine("Path: ", state.CurrentPath);
						if (openPath != null)
						{
							state.SetCurrentPath(openPath);
							statusOffset = 0;
						}
					}
					break;

				case ConsoleKey.C:
					if (!key.Modifiers.HasFlag(ConsoleModifiers.Control))
					{
						string cmd = ReadStatusLine("Cmd: ", "");
						if (cmd != null && cmd.Trim().Length > 0)
						{
							try
							{
								notificationManager.AddNotification($"Running: {cmd}", 1000, ConsoleColor.Yellow);
								
								var process = new Process
								{
									StartInfo = new ProcessStartInfo
									{
										FileName = OSDetector.IsWindows() ? "cmd.exe" : "/bin/bash",
										Arguments = OSDetector.IsWindows() ? $"/C {cmd}" : $"-c \"{cmd}\"",
										WorkingDirectory = state.CurrentPath,
										RedirectStandardOutput = true,
										RedirectStandardError = true,
										RedirectStandardInput = true,
										CreateNoWindow = true,
										UseShellExecute = false
									}
								};

								Console.Clear();
								Console.SetCursorPosition(0, 0);

								process.OutputDataReceived += (sender, e) =>
								{
									if (!string.IsNullOrEmpty(e.Data))
										Console.WriteLine(e.Data);
								};

								process.ErrorDataReceived += (sender, e) =>
								{
									if (!string.IsNullOrEmpty(e.Data))
									{
										var originalColor = Console.ForegroundColor;
										Console.ForegroundColor = ConsoleColor.Red;
										Console.Error.WriteLine(e.Data);
										Console.ForegroundColor = originalColor;
									}
								};

								process.Start();
								process.BeginOutputReadLine();
								process.BeginErrorReadLine();
								process.WaitForExit();

								if (process.ExitCode != 0)
								{
									Console.ForegroundColor = ConsoleColor.Yellow;
									Console.WriteLine($"\nProcess exited with code: {process.ExitCode}");
									Console.ResetColor();
								}
								else
								{
									notificationManager.AddNotification("Command completed successfully", 1000, ConsoleColor.Green);
								}

								Helpers.AnyKeyToContinue();
								Console.Clear();
							}
							catch (Exception ex)
							{
								notificationManager.AddNotification($"Error: {ex.Message}", 2000, ConsoleColor.Red);
							}
						}
					}
					break;
			}
		}

		notificationManager.Dispose();
		Console.Clear();
		Console.CursorVisible = true;
	}
}

/* end of the beginning */