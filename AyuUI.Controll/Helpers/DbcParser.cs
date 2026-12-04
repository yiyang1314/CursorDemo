using AyuUI.Controll.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace AyuUI.Controll.Helpers
{
    public static class DbcParser
    {
        private static readonly Regex MsgRegex = new Regex(
            @"^BO_\s+(\d+)\s+(\w+)\s*:\s*(\d+)\s+(\w+)",
            RegexOptions.Compiled);

        private static readonly Regex SigRegex = new Regex(
            @"^\s*SG_\s+(\w+)\s*(?:[Mm]\d*\s*)?:\s*(\d+)\|(\d+)@([01])([+-])\s*\(([^,]+),([^)]+)\)\s*\[([^|]+)\|([^\]]+)\]\s*""([^""]*)""",
            RegexOptions.Compiled);

        private static readonly Regex ValHeaderRegex = new Regex(
            @"^VAL_\s+(-?\d+)\s+(\w+)\s+(.*?)\s*;\s*$",
            RegexOptions.Compiled);

        private static readonly Regex ValPairRegex = new Regex(
            @"(-?\d+)\s+""([^""]*)""",
            RegexOptions.Compiled);

        public static Dictionary<uint, DbcMessage> ParseFile(string filePath, Encoding encoding = null)
        {
            encoding ??= Encoding.UTF8;
            var lines = File.ReadAllLines(filePath, encoding);
            return ParseLines(lines);
        }

        public static Dictionary<uint, DbcMessage> ParseLines(IEnumerable<string> lines)
        {
            var messages = new Dictionary<uint, DbcMessage>();
            var globalSignalEnums = new Dictionary<string, List<DbcEnumOption>>();

            DbcMessage currentMsg = null;
            StringBuilder pendingValBuilder = null;

            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line)) continue;

                if (pendingValBuilder != null || line.StartsWith("VAL_"))
                {
                    pendingValBuilder ??= new StringBuilder();
                    if (pendingValBuilder.Length > 0) pendingValBuilder.Append(' ');
                    pendingValBuilder.Append(line);

                    if (line.EndsWith(";"))
                    {
                        ApplyValStatement(pendingValBuilder.ToString(), messages, globalSignalEnums);
                        pendingValBuilder = null;
                    }
                    continue;
                }

                var msgMatch = MsgRegex.Match(line);
                if (msgMatch.Success)
                {
                    uint rawId = uint.Parse(msgMatch.Groups[1].Value, CultureInfo.InvariantCulture);
                    bool isExtended = (rawId & 0x80000000) != 0;
                    uint cleanId = rawId & 0x1FFFFFFF;

                    currentMsg = new DbcMessage
                    {
                        Id = cleanId,
                        IsExtended = isExtended,
                        Name = msgMatch.Groups[2].Value,
                        Dlc = int.Parse(msgMatch.Groups[3].Value, CultureInfo.InvariantCulture),
                        Transmitter = msgMatch.Groups[4].Value
                    };

                    if (rawId != 0xC0000000)
                        messages[cleanId] = currentMsg;
                    else
                        currentMsg = null;
                    continue;
                }

                if (currentMsg != null && line.StartsWith("SG_"))
                {
                    var sigMatch = SigRegex.Match(line);
                    if (sigMatch.Success)
                    {
                        var sig = new DbcSignal
                        {
                            Name = sigMatch.Groups[1].Value,
                            StartBit = int.Parse(sigMatch.Groups[2].Value, CultureInfo.InvariantCulture),
                            Length = int.Parse(sigMatch.Groups[3].Value, CultureInfo.InvariantCulture),
                            ByteOrder = sigMatch.Groups[4].Value == "1" ? ByteOrder.Intel : ByteOrder.Motorola,
                            IsSigned = sigMatch.Groups[5].Value == "-",
                            Factor = double.Parse(sigMatch.Groups[6].Value, CultureInfo.InvariantCulture),
                            Offset = double.Parse(sigMatch.Groups[7].Value, CultureInfo.InvariantCulture),
                            Minimum = double.Parse(sigMatch.Groups[8].Value, CultureInfo.InvariantCulture),
                            Maximum = double.Parse(sigMatch.Groups[9].Value, CultureInfo.InvariantCulture),
                            Unit = sigMatch.Groups[10].Value
                        };
                        currentMsg.Signals[sig.Name] = sig;
                    }
                }
            }

            foreach (var msg in messages.Values)
            {
                foreach (var sig in msg.Signals.Values)
                {
                    if (!sig.HasEnum && globalSignalEnums.TryGetValue(sig.Name, out var opts))
                    {
                        foreach (var opt in opts) sig.EnumOptions.Add(opt);
                    }
                    sig.RefreshEnumState();
                }
            }

            return messages;
        }

        private static void ApplyValStatement(
            string valStatement,
            Dictionary<uint, DbcMessage> messages,
            Dictionary<string, List<DbcEnumOption>> globalSignalEnums)
        {
            var match = ValHeaderRegex.Match(valStatement);
            if (!match.Success) return;

            long rawIdSigned = long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            string signalName = match.Groups[2].Value;
            string pairsPart = match.Groups[3].Value;

            var options = new List<DbcEnumOption>();
            foreach (Match pairMatch in ValPairRegex.Matches(pairsPart))
            {
                options.Add(new DbcEnumOption
                {
                    RawValue = long.Parse(pairMatch.Groups[1].Value, CultureInfo.InvariantCulture),
                    Label = pairMatch.Groups[2].Value
                });
            }

            if (options.Count == 0) return;

            if (rawIdSigned == -1 || (ulong)rawIdSigned == 0xFFFFFFFFUL)
            {
                globalSignalEnums[signalName] = options;
                return;
            }

            uint rawId = unchecked((uint)rawIdSigned);
            uint cleanId = rawId & 0x1FFFFFFF;

            if (messages.TryGetValue(cleanId, out var msg) &&
                msg.Signals.TryGetValue(signalName, out var sig))
            {
                sig.EnumOptions.Clear();
                foreach (var opt in options)
                {
                    sig.EnumOptions.Add(opt);
                }
            }
        }
    }
    public enum ByteOrder
    {
        Motorola = 0,
        Intel = 1
    }

    public class DbcEnumOption
    {
        public long RawValue { get; set; }
        public string Label { get; set; }
        public string DisplayText => $"{RawValue} - {Label}";

        public override bool Equals(object obj) =>
            obj is DbcEnumOption other && RawValue == other.RawValue && Label == other.Label;

        public override int GetHashCode() => (int)(RawValue * Label.GetHashCode());
    }

    public class DbcSignal : ViewModelBase
    {
        private double _currentPhysicalValue;
        private string _currentEnumText = string.Empty;
        private DbcEnumOption _selectedEnumOption;
        private bool _isUpdatingValue;

        public string Name { get; set; }
        public int StartBit { get; set; }
        public int Length { get; set; }
        public ByteOrder ByteOrder { get; set; }
        public bool IsSigned { get; set; }
        public double Factor { get; set; }
        public double Offset { get; set; }
        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public string Unit { get; set; }

        public ObservableCollection<DbcEnumOption> EnumOptions { get; } = new ObservableCollection<DbcEnumOption>();
        public bool HasEnum => EnumOptions.Count > 0;

        public double CurrentPhysicalValue
        {
            get => _currentPhysicalValue;
            set
            {
                if (Math.Abs(_currentPhysicalValue - value) <= 1e-9) return;
                _currentPhysicalValue = value;
                OnPropertyChanged();

                if (_isUpdatingValue) return;
                _isUpdatingValue = true;
                try
                {
                    CurrentEnumText = ResolveEnumLabelByPhysical(value);
                    SelectedEnumOption = FindEnumOptionByPhysical(value);
                }
                finally
                {
                    _isUpdatingValue = false;
                }
            }
        }

        public DbcEnumOption SelectedEnumOption
        {
            get => _selectedEnumOption;
            set
            {
                if (Equals(_selectedEnumOption, value)) return;
                _selectedEnumOption = value;
                OnPropertyChanged();

                if (_isUpdatingValue) return;
                _isUpdatingValue = true;
                try
                {
                    if (value != null)
                    {
                        _currentPhysicalValue = ConvertRawToPhysical(value.RawValue);
                        CurrentEnumText = value.Label;
                        OnPropertyChanged(nameof(CurrentPhysicalValue));
                    }
                }
                finally
                {
                    _isUpdatingValue = false;
                }
            }
        }

        public string CurrentEnumText
        {
            get => _currentEnumText;
            private set
            {
                if (_currentEnumText == value) return;
                _currentEnumText = value;
                OnPropertyChanged();
            }
        }

        public void RefreshEnumState()
        {
            _isUpdatingValue = true;
            try
            {
                CurrentEnumText = ResolveEnumLabelByPhysical(_currentPhysicalValue);
                SelectedEnumOption = FindEnumOptionByPhysical(_currentPhysicalValue);
            }
            finally
            {
                _isUpdatingValue = false;
            }
        }

        public DbcEnumOption FindEnumOptionByPhysical(double physicalValue)
        {
            if (!HasEnum || Math.Abs(Factor) < 1e-12) return null;
            long raw = (long)Math.Round((physicalValue - Offset) / Factor);
            return EnumOptions.FirstOrDefault(o => o.RawValue == raw);
        }

        public string ResolveEnumLabelByPhysical(double physicalValue)
        {
            if (!HasEnum || Math.Abs(Factor) < 1e-12) return string.Empty;
            long raw = (long)Math.Round((physicalValue - Offset) / Factor);
            var matched = EnumOptions.FirstOrDefault(o => o.RawValue == raw);
            return matched != null ? matched.Label : $"未知值 ({raw})";
        }

        public double ConvertRawToPhysical(long rawValue) => rawValue * Factor + Offset;
    }

    public class DbcMessage : ViewModelBase
    {
        private byte[] _lastPayload = Array.Empty<byte>();
        private string _lastHexPayload = string.Empty;

        public uint Id { get; set; }
        public bool IsExtended { get; set; }
        public string Name { get; set; }
        public int Dlc { get; set; }
        public string Transmitter { get; set; }
        public Dictionary<string, DbcSignal> Signals { get; } = new Dictionary<string, DbcSignal>();

        public byte[] LastPayload
        {
            get => _lastPayload;
            set
            {
                _lastPayload = value ?? Array.Empty<byte>();
                LastHexPayload = BitConverter.ToString(_lastPayload).Replace("-", " ");
                OnPropertyChanged();
            }
        }

        public string LastHexPayload
        {
            get => _lastHexPayload;
            set
            {
                if (_lastHexPayload == value) return;
                _lastHexPayload = value;
                OnPropertyChanged();
            }
        }

        public string DisplayTitle => $"[0x{Id:X3} / {Id}] {Name} (DLC:{Dlc})";
    }
}
