/*
this file is port of the https://github.com/kerem3338/argd Command System.
Originally written in the great D Programming Language.

auto-generated :/
*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ArgD
{
    public enum ArgCollectionType
    {
        Exact,
        Minimum,
        Any,
        None,
        Below,
        Above
    }

    public struct Option
    {
        public string LongName { get; set; }
        public string ShortName { get; set; }
        public string Description { get; set; }
        public string ValueName { get; set; }

        public Option(string longName, string shortName = "", string description = "", string valueName = "")
        {
            LongName = longName;
            ShortName = shortName;
            Description = description;
            ValueName = valueName;
        }
    }

    public struct CommandResult
    {
        public bool Success { get; }
        public string Message { get; }
        public int ExitCode { get; }

        private CommandResult(bool success, string message, int exitCode)
        {
            Success = success;
            Message = message;
            ExitCode = exitCode;
        }

        public static CommandResult Ok(string message = "") => new CommandResult(true, message, 0);
        public static CommandResult Error(string message, int exitCode = 1) => new CommandResult(false, message, exitCode);
    }

    public abstract class Command
    {
        public string Name { get; protected set; }
        public string Description { get; set; } = "No description";
        public string Usage { get; set; } = "[options]";
        public ArgCollectionType ArgCollectionType { get; set; } = ArgCollectionType.Any;
        public int ArgCount { get; set; } = 0;
        public bool ParseOptions { get; set; } = true;
        public string HelpLongName { get; set; } = "--help";
        public string HelpShortName { get; set; } = "-h";

        protected Dictionary<string, Command> SubCommands { get; } = new Dictionary<string, Command>();
        protected List<string> Options { get; set; } = new List<string>();
        protected Dictionary<string, string> OptionValues { get; set; } = new Dictionary<string, string>();
        protected List<Option> RegisteredOptions { get; } = new List<Option>();

        protected Command(string name, bool withHelp = true)
        {
            Name = name;
            if (withHelp)
                RegisterSubCommand(new HelpSubCommand(this, HelpLongName, HelpShortName));
        }

        private string Norm(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (name.StartsWith("--")) return name.Substring(2);
            if (name.StartsWith("-")) return name.Substring(1);
            return name;
        }

        protected bool HasOption(string longName, string shortName = "")
        {
            string nL = Norm(longName);
            string nS = !string.IsNullOrEmpty(shortName) ? Norm(shortName) : "";

            foreach (var opt in Options)
            {
                string nO = Norm(opt);
                if (nO == nL || (!string.IsNullOrEmpty(nS) && nO == nS))
                    return true;
            }
            return false;
        }

        protected string GetOption(string longName, string shortName = "", string defaultValue = "")
        {
            string nL = Norm(longName);
            string nS = !string.IsNullOrEmpty(shortName) ? Norm(shortName) : "";

            foreach (var kv in OptionValues)
            {
                string nK = Norm(kv.Key);
                if (nK == nL || (!string.IsNullOrEmpty(nS) && nK == nS))
                    return kv.Value;
            }
            return defaultValue;
        }

        public void RegisterSubCommand(Command cmd)
        {
            SubCommands[cmd.Name] = cmd;
        }

        public void AddOption(string longName, string shortName = "", string description = "", string valueName = "")
        {
            RegisteredOptions.Add(new Option(longName, shortName, description, valueName));
        }

        private bool IsOptionWithValue(string name)
        {
            string n = Norm(name);
            foreach (var opt in RegisteredOptions)
            {
                if (Norm(opt.LongName) == n || (!string.IsNullOrEmpty(opt.ShortName) && Norm(opt.ShortName) == n))
                    return !string.IsNullOrEmpty(opt.ValueName);
            }
            return false;
        }

        private bool IsRegistered(string name)
        {
            string n = Norm(name);
            if (n == Norm(HelpLongName) || (!string.IsNullOrEmpty(HelpShortName) && n == Norm(HelpShortName)))
            {
                return SubCommands.ContainsKey(HelpLongName);
            }

            foreach (var opt in RegisteredOptions)
            {
                if (Norm(opt.LongName) == n || (!string.IsNullOrEmpty(opt.ShortName) && Norm(opt.ShortName) == n))
                    return true;
            }
            return false;
        }

        public CommandResult Handle(string[] inputArgs, string[] globalOpts = null, Dictionary<string, string> inheritedValues = null)
        {
            var args = new List<string>();
            var preEndArgs = new List<string>();
            var postEndArgs = new List<string>();
            var opts = new List<string>();
            var values = new Dictionary<string, string>();

            bool endOfOptions = false;
            for (int i = 0; i < inputArgs.Length; i++)
            {
                string arg = inputArgs[i];

                if (!endOfOptions && arg == "--")
                {
                    endOfOptions = true;
                    continue;
                }

                if (!endOfOptions && ParseOptions && arg.Length > 1 && arg[0] == '-')
                {
                    int eqIdx = arg.IndexOf('=');
                    if (eqIdx > 0)
                    {
                        string key = arg.Substring(0, eqIdx);
                        string val = arg.Substring(eqIdx + 1);
                        opts.Add(key);
                        values[key] = val;
                    }
                    else if (arg.StartsWith("--"))
                    {
                        opts.Add(arg);
                        if (IsOptionWithValue(arg) && i + 1 < inputArgs.Length)
                        {
                            values[arg] = inputArgs[i + 1];
                            i++;
                        }
                    }
                    else
                    {
                        if (IsRegistered(arg))
                        {
                            opts.Add(arg);
                            if (IsOptionWithValue(arg) && i + 1 < inputArgs.Length)
                            {
                                values[arg] = inputArgs[i + 1];
                                i++;
                            }
                        }
                        else if (arg.Length > 2)
                        {
                            foreach (char c in arg.Substring(1))
                            {
                                string bundled = "-" + c;
                                opts.Add(bundled);
                            }
                        }
                        else
                        {
                            opts.Add(arg);
                            if (IsOptionWithValue(arg) && i + 1 < inputArgs.Length)
                            {
                                values[arg] = inputArgs[i + 1];
                                i++;
                            }
                        }
                    }
                }
                else
                {
                    if (!endOfOptions && preEndArgs.Count == 0 && SubCommands.ContainsKey(arg))
                    {
                        var passOpts = opts.Concat(globalOpts ?? Array.Empty<string>()).ToList();
                        if (inheritedValues != null)
                        {
                            foreach (var kv in inheritedValues)
                            {
                                if (!values.ContainsKey(kv.Key))
                                    values[kv.Key] = kv.Value;
                            }
                        }
                        Options = passOpts;
                        OptionValues = values;

                        // Detect verbose/quiet at THIS level
                        string tvLong = "--verbose", tvShort = "-v";
                        string tqLong = "--quiet", tqShort = "-q";

                        foreach (var opt in RegisteredOptions)
                        {
                            string nl = Norm(opt.LongName).ToLower();
                            if (nl == "verbose") { tvLong = opt.LongName; tvShort = opt.ShortName; }
                            else if (nl == "quiet") { tqLong = opt.LongName; tqShort = opt.ShortName; }
                        }

                        bool pv = passOpts.Any(o => Norm(o) == Norm(tvLong) || (!string.IsNullOrEmpty(tvShort) && Norm(o) == Norm(tvShort)));
                        bool pq = passOpts.Any(o => Norm(o) == Norm(tqLong) || (!string.IsNullOrEmpty(tqShort) && Norm(o) == Norm(tqShort)));

                        // Look ahead in remaining args
                        for (int j = i + 1; j < inputArgs.Length; j++)
                        {
                            string remArg = inputArgs[j];
                            if (remArg.Length > 1 && remArg[0] == '-')
                            {
                                string rn = Norm(remArg);
                                if (rn == Norm(tvLong) || (!string.IsNullOrEmpty(tvShort) && rn == Norm(tvShort))) pv = true;
                                if (rn == Norm(tqLong) || (!string.IsNullOrEmpty(tqShort) && rn == Norm(tqShort))) pq = true;
                            }
                        }

                        if (pv && !passOpts.Any(o => Norm(o) == "verbose")) passOpts.Add("--verbose");
                        if (pq && !passOpts.Any(o => Norm(o) == "quiet")) passOpts.Add("--quiet");

                        Options = passOpts;
                        return SubCommands[arg].Handle(inputArgs.Skip(i + 1).ToArray(), Options.ToArray(), OptionValues);
                    }

                    args.Add(arg);
                    if (!endOfOptions) preEndArgs.Add(arg);
                    else postEndArgs.Add(arg);
                }
            }

            Options = opts.Concat(globalOpts ?? Array.Empty<string>()).ToList();
            if (inheritedValues != null)
            {
                foreach (var kv in inheritedValues)
                {
                    if (!values.ContainsKey(kv.Key))
                        values[kv.Key] = kv.Value;
                }
            }
            OptionValues = values;

            if (HasOption(HelpLongName, HelpShortName) && SubCommands.ContainsKey(HelpLongName))
                return CommandResult.Ok(BuildHelp());

            if (!ValidateArgs(args.ToArray()))
                return CommandResult.Error($"Invalid arguments. Expected {ArgCount} but got {args.Count}\n\n{BuildHelp()}");

            string vLong = "--verbose", vShort = "-v";
            string qLong = "--quiet", qShort = "-q";

            foreach (var opt in RegisteredOptions)
            {
                string normalizedLong = Norm(opt.LongName).ToLower();
                if (normalizedLong == "verbose")
                {
                    vLong = opt.LongName;
                    vShort = opt.ShortName;
                }
                else if (normalizedLong == "quiet")
                {
                    qLong = opt.LongName;
                    qShort = opt.ShortName;
                }
            }

            bool verbose = HasOption(vLong, vShort) || HasOption(vLong);
            bool quiet = HasOption(qLong, qShort) || HasOption(qLong);

            return OnExecute(args.ToArray(), verbose, quiet);
        }

        protected virtual bool ValidateArgs(string[] args)
        {
            switch (ArgCollectionType)
            {
                case ArgCollectionType.Exact: return args.Length == ArgCount;
                case ArgCollectionType.Minimum: return args.Length >= ArgCount;
                case ArgCollectionType.Any: return true;
                case ArgCollectionType.None: return args.Length == 0;
                case ArgCollectionType.Below: return args.Length < ArgCount;
                case ArgCollectionType.Above: return args.Length > ArgCount;
                default: return true;
            }
        }

        public virtual string BuildHelp()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Usage: {(string.IsNullOrEmpty(Name) ? "" : Name + " ")}{Usage}");
            sb.AppendLine();
            sb.AppendLine(Description);
            sb.AppendLine();

            if (SubCommands.Count > 1)
            {
                sb.AppendLine("Subcommands:");
                foreach (var cmd in SubCommands)
                {
                    if (cmd.Key != HelpLongName)
                        sb.AppendLine($"  {cmd.Key,-30} {cmd.Value.Description}");
                }
                sb.AppendLine();
            }

            sb.AppendLine("Options:");
            sb.AppendLine($"  {HelpShortName}, {HelpLongName,-27} Show this help message");
            foreach (var opt in RegisteredOptions)
            {
                string flags = opt.LongName;
                if (!string.IsNullOrEmpty(opt.ValueName))
                    flags += $"=<{opt.ValueName}>";
                if (!string.IsNullOrEmpty(opt.ShortName))
                    flags = opt.ShortName + ", " + flags;
                sb.AppendLine($"  {flags,-30} {opt.Description}");
            }

            return sb.ToString();
        }

        protected virtual string BuildMarkdown(int depth = 1)
        {
            string h = new string('#', Math.Min(depth, 6));

            var sb = new StringBuilder();
            sb.AppendLine($"{h} `{(string.IsNullOrEmpty(Name) ? "Command" : Name)}`");
            sb.AppendLine();
            sb.AppendLine(Description);
            sb.AppendLine();
            sb.AppendLine($"**Usage:** `{(string.IsNullOrEmpty(Name) ? "" : Name + " ")}{Usage}`");
            sb.AppendLine();

            sb.AppendLine($"{h}# Options");
            sb.AppendLine();
            sb.AppendLine("| Option | Description |");
            sb.AppendLine("|--------|-------------|");
            sb.AppendLine($"| `{HelpShortName}, {HelpLongName}` | Show this help message |");
            foreach (var opt in RegisteredOptions)
            {
                string flags = opt.LongName;
                if (!string.IsNullOrEmpty(opt.ValueName))
                    flags += $"=&lt;{opt.ValueName}&gt;";
                if (!string.IsNullOrEmpty(opt.ShortName))
                    flags = opt.ShortName + ", " + flags;
                sb.AppendLine($"| `{EscapeHtml(flags)}` | {EscapeHtml(opt.Description)} |");
            }
            sb.AppendLine();

            if (SubCommands.Count > 1)
            {
                sb.AppendLine($"{h}# Subcommands");
                sb.AppendLine();
                foreach (var cmd in SubCommands)
                {
                    if (cmd.Key != HelpLongName)
                    {
                        sb.Append(cmd.Value.BuildMarkdown(depth + 1));
                    }
                }
            }

            return sb.ToString();
        }

        private string EscapeHtml(string s)
        {
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        public string BuildHTML(bool fullPage = true)
        {
            return BuildHTMLInner(fullPage, 1);
        }

        private string BuildHTMLInner(bool fullPage, int depth)
        {
            var sb = new StringBuilder();

            if (fullPage)
            {
                sb.AppendLine("<!DOCTYPE html>");
                sb.AppendLine("<html lang=\"en\">");
                sb.AppendLine("<head>");
                sb.AppendLine("    <meta charset=\"UTF-8\">");
                sb.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
                sb.AppendLine($"    <title>Documentation - {EscapeHtml(string.IsNullOrEmpty(Name) ? "App" : Name)}</title>");
                sb.AppendLine("    <style>");
                sb.AppendLine("        :root { --bg: #0f172a; --card: #1e293b; --text: #f8fafc; --accent: #38bdf8; --dim: #94a3b8; }");
                sb.AppendLine("        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background: var(--bg); color: var(--text); line-height: 1.6; margin: 0; padding: 2rem; }");
                sb.AppendLine("        .container { max-width: 900px; margin: 0 auto; }");
                sb.AppendLine("        .command-card { background: var(--card); padding: 1.5rem; border-radius: 12px; margin-bottom: 1.5rem; border-left: 4px solid var(--accent); box-shadow: 0 4px 6px -1px rgb(0 0 0 / 0.3); }");
                sb.AppendLine("        .command-card.sub { border-left-color: var(--dim); background: #162032; }");
                sb.AppendLine("        h1, h2, h3, h4 { color: var(--accent); margin-top: 0; }");
                sb.AppendLine("        h2 { color: #7dd3fc; }");
                sb.AppendLine("        h3, h4 { color: var(--dim); }");
                sb.AppendLine("        code { background: #000; padding: 0.2rem 0.4rem; border-radius: 4px; font-family: monospace; color: #ef4444; }");
                sb.AppendLine("        .usage { background: #000; padding: 1rem; border-radius: 8px; font-family: monospace; overflow-x: auto; margin: 1rem 0; border: 1px solid #334155; }");
                sb.AppendLine("        table { width: 100%; border-collapse: collapse; margin-block: 1rem; }");
                sb.AppendLine("        th { text-align: left; border-bottom: 2px solid var(--dim); padding: 0.5rem; color: var(--accent); }");
                sb.AppendLine("        td { padding: 0.5rem; border-bottom: 1px solid #334155; }");
                sb.AppendLine("        .subcommands { margin-left: 1.5rem; border-left: 2px dashed #334155; padding-left: 1.5rem; margin-top: 1rem; }");
                sb.AppendLine("    </style>");
                sb.AppendLine("</head>");
                sb.AppendLine("<body>");
                sb.AppendLine("<div class=\"container\">");
            }

            string cardClass = depth == 1 ? "command-card" : "command-card sub";
            string h = $"h{Math.Min(depth, 4)}";

            sb.AppendLine($"<div class=\"{cardClass}\">");
            sb.AppendLine($"  <{h}>{(string.IsNullOrEmpty(Name) ? "Command" : EscapeHtml(Name))}</{h}>");
            sb.AppendLine($"  <p>{EscapeHtml(Description)}</p>");
            sb.AppendLine($"  <div class=\"usage\"><strong>Usage:</strong> {EscapeHtml((string.IsNullOrEmpty(Name) ? "" : Name + " ") + Usage)}</div>");

            if (RegisteredOptions.Count > 0)
            {
                string oh = $"h{Math.Min(depth + 1, 4)}";
                sb.AppendLine($"  <{oh}>Options</{oh}>");
                sb.AppendLine("  <table>");
                sb.AppendLine("    <tr><th>Flag</th><th>Description</th></tr>");
                sb.AppendLine($"    <tr><td><code>{EscapeHtml(HelpShortName + ", " + HelpLongName)}</code></td><td>Show this help message</td></tr>");
                foreach (var opt in RegisteredOptions)
                {
                    string flags = opt.LongName;
                    if (!string.IsNullOrEmpty(opt.ValueName))
                        flags += "=<" + opt.ValueName + ">";
                    if (!string.IsNullOrEmpty(opt.ShortName))
                        flags = opt.ShortName + ", " + flags;
                    sb.AppendLine($"    <tr><td><code>{EscapeHtml(flags)}</code></td><td>{EscapeHtml(opt.Description)}</td></tr>");
                }
                sb.AppendLine("  </table>");
            }

            sb.AppendLine("</div>");

            bool hasSubs = SubCommands.Any(c => c.Key != HelpLongName);
            if (hasSubs)
            {
                sb.AppendLine("<div class=\"subcommands\">");
                foreach (var cmd in SubCommands)
                {
                    if (cmd.Key != HelpLongName)
                        sb.Append(cmd.Value.BuildHTMLInner(false, depth + 1));
                }
                sb.AppendLine("</div>");
            }

            if (fullPage)
            {
                sb.AppendLine("</div>");
                sb.AppendLine("</body>");
                sb.AppendLine("</html>");
            }

            return sb.ToString();
        }

        protected abstract CommandResult OnExecute(string[] args, bool verbose, bool quiet);
    }

    public class HelpSubCommand : Command
    {
        private Command _parent;

        public HelpSubCommand(Command parent, string longName, string shortName) : base(longName, false)
        {
            _parent = parent;
            Description = $"Show help for {parent.Name}";
        }

        protected override CommandResult OnExecute(string[] args, bool verbose, bool quiet)
        {
            return CommandResult.Ok(_parent.BuildHelp());
        }
    }

    public static class ArgParser
    {
        public static string[] ParseArgs(string cmd)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;

            foreach (char c in cmd)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }
                if (c == ' ' && !inQuotes)
                {
                    if (sb.Length > 0)
                    {
                        result.Add(sb.ToString());
                        sb.Clear();
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }
            if (sb.Length > 0)
                result.Add(sb.ToString());

            return result.ToArray();
        }
    }

    
}