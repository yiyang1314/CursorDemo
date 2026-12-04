using AyuUI.Controll.Commands;
using AyuUI.Controll.Helpers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace JDCloudChat.Models
{
    public class DbcModel : AyuUI.Controll.ViewModels.ViewModelBase
    {
        private Dictionary<uint, DbcMessage> _messageMap = new Dictionary<uint, DbcMessage>();
        private DbcMessage _selectedMessage;
        private string _hexPayloadText = string.Empty;
        private string _statusText = "未加载 DBC";
        private string _logText = string.Empty;
        private bool _isSyncing;

        public ObservableCollection<DbcMessage> Messages { get; } = new ObservableCollection<DbcMessage>();
        public ObservableCollection<DbcSignal> CurrentSignals { get; } = new ObservableCollection<DbcSignal>();

        public DbcMessage SelectedMessage
        {
            get => _selectedMessage;
            set
            {
                if (ReferenceEquals(_selectedMessage, value)) return;
                DetachCurrentSignalListeners();
                _selectedMessage = value;
                OnPropertyChanged();
                LoadSignalsForSelectedMessage();
            }
        }

        public string HexPayloadText
        {
            get => _hexPayloadText;
            set
            {
                if (_hexPayloadText == value) return;
                _hexPayloadText = value;
                OnPropertyChanged();

                if (_isSyncing || _selectedMessage == null) return;
                if (TryParseHexString(_hexPayloadText, _selectedMessage.Dlc, out byte[] bytes))
                {
                    ApplyDecodedPayload(bytes, logResult: false);
                }
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText == value) return;
                _statusText = value;
                OnPropertyChanged();
            }
        }

        public string LogText
        {
            get => _logText;
            set
            {
                if (_logText == value) return;
                _logText = value;
                OnPropertyChanged();
            }
        }

        public ICommand LoadDemoCommand { get; }
        public ICommand SignalsToHexCommand { get; }
        public ICommand HexToSignalsCommand { get; }
        public ICommand SendCanCommand { get; }

        public DbcModel()
        {
            LoadDemoCommand = new RelayCommand(() => LoadDemoDbc());
            SignalsToHexCommand = new RelayCommand(() => PackSignalsToHex(), () => SelectedMessage != null);
            HexToSignalsCommand = new RelayCommand(() => DecodeHexToSignals(showErrorLog: true), () => SelectedMessage != null);
            SendCanCommand = new RelayCommand(() => SendCanMessage(), () => SelectedMessage != null);

            LoadDemoDbc();
        }

        public void LoadDbcFromFile(string filePath)
        {
           // Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var parsed = DbcParser.ParseFile(filePath, Encoding.GetEncoding("GBK"));
            ApplyParsedMessages(parsed, $"已加载 DBC 文件: {filePath}，共 {parsed.Count} 条报文。");
        }

        public void LoadDemoDbc()
        {
            string[] demoLines =
            {
                "BO_ 256 EngineData: 8 ECU1",
                " SG_ EngineSpeed : 0|16@1+ (0.25,0) [0|16383.75] \"rpm\" Vector__XXX",
                " SG_ CoolantTemp : 16|8@1- (1,-40) [-40|215] \"degC\" Vector__XXX",
                " SG_ GearState : 24|4@1+ (1,0) [0|3] \"\" Vector__XXX",
                " SG_ TorqueRequest : 31|12@0- (0.5,0) [-1024|1023.5] \"Nm\" Vector__XXX",
                "VAL_ 256 GearState 0 \"Park\" 1 \"Reverse\" 2 \"Neutral\" 3 \"Drive\" ;",
                "BO_ 512 BodyControl: 8 BCM",
                " SG_ VehicleSpeed : 0|12@1+ (0.1,0) [0|409.5] \"km/h\" Vector__XXX",
                " SG_ LightSwitch : 12|2@1+ (1,0) [0|2] \"\" Vector__XXX",
                "VAL_ 512 LightSwitch 0 \"Off\" 1 \"Position\" 2 \"LowBeam\" ;"
            };

            var parsed = DbcParser.ParseLines(demoLines);
            ApplyParsedMessages(parsed, "已载入示例 DBC（包含 0x100 EngineData 与 0x200 BodyControl）。");
        }

        private void ApplyParsedMessages(Dictionary<uint, DbcMessage> parsed, string logMsg)
        {
            _messageMap = parsed;
            Messages.Clear();
            foreach (var msg in _messageMap.Values)
            {
                Messages.Add(msg);
            }

            StatusText = $"已载入 {Messages.Count} 条报文";
            SelectedMessage = Messages.LastOrDefault();
            AppendLog(logMsg);
        }

        private void LoadSignalsForSelectedMessage()
        {
            CurrentSignals.Clear();
            if (_selectedMessage == null)
            {
                HexPayloadText = string.Empty;
                return;
            }

            foreach (var sig in _selectedMessage.Signals.Values)
            {
                sig.RefreshEnumState();
                sig.PropertyChanged += OnSignalPropertyChanged;
                CurrentSignals.Add(sig);
            }

            _isSyncing = true;
            if (_selectedMessage.LastPayload.Length != _selectedMessage.Dlc)
            {
                _selectedMessage.LastPayload = EncodeCurrentSignalsToBytes();
            }
            HexPayloadText = _selectedMessage.LastHexPayload;
            _isSyncing = false;
        }

        private void DetachCurrentSignalListeners()
        {
            foreach (var sig in CurrentSignals)
            {
                sig.PropertyChanged -= OnSignalPropertyChanged;
            }
        }

        private void OnSignalPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_isSyncing || _selectedMessage == null) return;
            if (e.PropertyName == nameof(DbcSignal.CurrentPhysicalValue))
            {
                _isSyncing = true;
                byte[] payload = EncodeCurrentSignalsToBytes();
                _selectedMessage.LastPayload = payload;
                HexPayloadText = _selectedMessage.LastHexPayload;
                _isSyncing = false;
            }
        }

        private byte[] EncodeCurrentSignalsToBytes()
        {
            if (_selectedMessage == null) return Array.Empty<byte>();
            var values = _selectedMessage.Signals.ToDictionary(k => k.Key, v => v.Value.CurrentPhysicalValue);
            return DbcCanHelper.EncodeMessage(_selectedMessage, values);
        }

        private void PackSignalsToHex()
        {
            if (_selectedMessage == null) return;
            byte[] payload = EncodeCurrentSignalsToBytes();
            _selectedMessage.LastPayload = payload;

            _isSyncing = true;
            HexPayloadText = _selectedMessage.LastHexPayload;
            _isSyncing = false;

            AppendLog($"[打包] {_selectedMessage.DisplayTitle} -> [{_selectedMessage.LastHexPayload}]");
        }

        private void DecodeHexToSignals(bool showErrorLog)
        {
            if (_selectedMessage == null) return;

            if (!TryParseHexString(HexPayloadText, _selectedMessage.Dlc, out byte[] bytes))
            {
                if (showErrorLog)
                {
                    AppendLog($"[提示] 字节码长度须为 {_selectedMessage.Dlc} 字节且格式为合法十六进制。");
                }
                return;
            }

            ApplyDecodedPayload(bytes, logResult: true);
        }

        private void ApplyDecodedPayload(byte[] bytes, bool logResult)
        {
            var decoded = DbcCanHelper.DecodeMessage(_selectedMessage, bytes);

            _isSyncing = true;
            _selectedMessage.LastPayload = bytes;
            foreach (var kv in decoded)
            {
                if (_selectedMessage.Signals.TryGetValue(kv.Key, out var sig))
                {
                    sig.CurrentPhysicalValue = kv.Value;
                    sig.RefreshEnumState();
                }
            }
            _isSyncing = false;

            if (logResult)
            {
                var summary = string.Join(", ", decoded.Select(x => $"{x.Key}={x.Value:G6}"));
                AppendLog($"[解包] [{_selectedMessage.LastHexPayload}] -> {summary}");
            }
        }

        private void SendCanMessage()
        {
            if (_selectedMessage == null) return;

            byte[] payload = EncodeCurrentSignalsToBytes();
            _selectedMessage.LastPayload = payload;

            _isSyncing = true;
            HexPayloadText = _selectedMessage.LastHexPayload;
            _isSyncing = false;

            // 在此处调用 CAN 硬件驱动发送接口，例如：
            // CanDriver.Send(_selectedMessage.Id, _selectedMessage.IsExtended, payload);

            var snapshot = string.Join(" | ",
                _selectedMessage.Signals.Values.Select(s =>
                    s.HasEnum ? $"{s.Name}={s.CurrentPhysicalValue} ({s.CurrentEnumText})" : $"{s.Name}={s.CurrentPhysicalValue}{s.Unit}"));

            AppendLog($"[发送 CAN] ID=0x{_selectedMessage.Id:X3} Hex=[{_selectedMessage.LastHexPayload}] | {snapshot}");
        }

        private static bool TryParseHexString(string hexText, int expectedLength, out byte[] result)
        {
            result = Array.Empty<byte>();
            if (string.IsNullOrWhiteSpace(hexText)) return false;

            string[] parts = hexText.Trim().Split(new[] { ' ', '-', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != expectedLength) return false;

            byte[] buffer = new byte[expectedLength];
            for (int i = 0; i < expectedLength; i++)
            {
                if (!byte.TryParse(parts[i], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out buffer[i]))
                    return false;
            }

            result = buffer;
            return true;
        }

        private void AppendLog(string message)
        {
            LogText += $"[{DateTime.Now:HH:mm:ss.fff}] {message}{Environment.NewLine}";
        }
    }
}
