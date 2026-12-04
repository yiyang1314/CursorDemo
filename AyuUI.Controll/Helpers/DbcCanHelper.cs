using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AyuUI.Controll.Helpers
{
    public static class DbcCanHelper
    {
        /// <summary>
        /// 【发送打包】将整帧所有信号物理值打包成 CAN 字节数组
        /// </summary>
        public static byte[] EncodeMessage(DbcMessage msg, Dictionary<string, double> signalPhysicalValues)
        {
            byte[] payload = new byte[msg.Dlc];
            foreach (var kv in signalPhysicalValues)
            {
                if (msg.Signals.TryGetValue(kv.Key, out var sig))
                {
                    PackSignal(payload, sig, kv.Value);
                }
            }
            return payload;
        }

        /// <summary>
        /// 【发送打包】将单个信号物理值写入字节数组
        /// </summary>
        public static void PackSignal(byte[] data, DbcSignal sig, double physicalValue)
        {
            long raw = (long)Math.Round((physicalValue - sig.Offset) / sig.Factor);

            if (sig.ByteOrder == ByteOrder.Intel)
            {
                for (int i = 0; i < sig.Length; i++)
                {
                    int bitPos = sig.StartBit + i;
                    int byteIdx = bitPos / 8;
                    int bitInByte = bitPos % 8;
                    if (byteIdx >= data.Length) break;

                    if (((raw >> i) & 1L) == 1)
                        data[byteIdx] |= (byte)(1 << bitInByte);
                    else
                        data[byteIdx] &= (byte)~(1 << bitInByte);
                }
            }
            else if (sig.ByteOrder == ByteOrder.Motorola)
            {
                int currentBit = sig.StartBit;
                for (int i = 0; i < sig.Length; i++)
                {
                    int byteIdx = currentBit / 8;
                    int bitInByte = currentBit % 8;
                    if (byteIdx >= data.Length) break;

                    long bitVal = (raw >> (sig.Length - 1 - i)) & 1L;
                    if (bitVal == 1)
                        data[byteIdx] |= (byte)(1 << bitInByte);
                    else
                        data[byteIdx] &= (byte)~(1 << bitInByte);

                    if (bitInByte == 0)
                        currentBit = (byteIdx + 1) * 8 + 7;
                    else
                        currentBit--;
                }
            }
        }

        /// <summary>
        /// 【接收解包】将收到的 CAN 字节数组解析为该报文下所有信号的物理值字典
        /// </summary>
        public static Dictionary<string, double> DecodeMessage(DbcMessage msg, byte[] data)
        {
            var result = new Dictionary<string, double>(msg.Signals.Count);
            foreach (var sig in msg.Signals.Values)
            {
                result[sig.Name] = UnpackSignal(data, sig);
            }
            return result;
        }

        /// <summary>
        /// 【接收解包】从字节数组中提取单个信号并还原为物理值
        /// </summary>
        public static double UnpackSignal(byte[] data, DbcSignal sig)
        {
            ulong rawUnsigned = 0;

            if (sig.ByteOrder == ByteOrder.Intel)
            {
                for (int i = 0; i < sig.Length; i++)
                {
                    int bitPos = sig.StartBit + i;
                    int byteIdx = bitPos / 8;
                    int bitInByte = bitPos % 8;
                    if (byteIdx >= data.Length) break;

                    ulong bitVal = ((ulong)data[byteIdx] >> bitInByte) & 1UL;
                    rawUnsigned |= (bitVal << i);
                }
            }
            else if (sig.ByteOrder == ByteOrder.Motorola)
            {
                int currentBit = sig.StartBit;
                for (int i = 0; i < sig.Length; i++)
                {
                    int byteIdx = currentBit / 8;
                    int bitInByte = currentBit % 8;
                    if (byteIdx >= data.Length) break;

                    ulong bitVal = ((ulong)data[byteIdx] >> bitInByte) & 1UL;
                    rawUnsigned = (rawUnsigned << 1) | bitVal;

                    if (bitInByte == 0)
                        currentBit = (byteIdx + 1) * 8 + 7;
                    else
                        currentBit--;
                }
            }

            if (sig.IsSigned && sig.Length > 0 && sig.Length < 64)
            {
                ulong signBit = 1UL << (sig.Length - 1);
                long rawSigned = (rawUnsigned & signBit) != 0
                    ? (long)(rawUnsigned | ~((1UL << sig.Length) - 1UL))
                    : (long)rawUnsigned;

                return rawSigned * sig.Factor + sig.Offset;
            }

            return rawUnsigned * sig.Factor + sig.Offset;
        }


        public static void UnitTest()
        {
            // 1. 解析 DBC 内容（实际文件可使用 DbcParser.ParseFile("your_file.dbc")）
            string[] sampleDbc =
            {
                "BO_ 256 EngineData: 8 ECU1",
                " SG_ EngineSpeed : 0|16@1+ (0.25,0) [0|16383.75] \"rpm\" Vector__XXX",
                " SG_ CoolantTemp : 16|8@1- (1,-40) [-40|215] \"degC\" Vector__XXX",
                " SG_ TorqueRequest : 31|12@0- (0.5,0) [-1024|1023.5] \"Nm\" Vector__XXX"
            };

            var dbcDict = DbcParser.ParseLines(sampleDbc);

            // 2. 打包发送测试
            uint targetId = 0x100; // 256
            if (dbcDict.TryGetValue(targetId, out var engineMsg))
            {
                // 打印解析出的信号字节序枚举
                foreach (var sig in engineMsg.Signals.Values)
                {
                    Console.WriteLine($"信号 [{sig.Name}] 字节序: {sig.ByteOrder}, 位宽: {sig.Length}, 起始位: {sig.StartBit}");
                }

                var txSignals = new Dictionary<string, double>
                {
                    { "EngineSpeed", 2500.5 },
                    { "CoolantTemp", 85.0 },
                    { "TorqueRequest", -120.5 }
                };

                byte[] canPayload = DbcCanHelper.EncodeMessage(engineMsg, txSignals);
                Console.WriteLine($"\n发送报文 ID=0x{engineMsg.Id:X3}, Payload={BitConverter.ToString(canPayload)}");

                // 3. 接收解包测试
                var rxSignals = DbcCanHelper.DecodeMessage(engineMsg, canPayload);
                Console.WriteLine("解包结果:");
                foreach (var kv in rxSignals)
                {
                    var sig = engineMsg.Signals[kv.Key];
                    Console.WriteLine($"  {kv.Key} ({sig.ByteOrder}) = {kv.Value} {sig.Unit}");
                }
            }

            // 4. 手动构造信号并显式指定 ByteOrder 枚举示例
            var customMsg = new DbcMessage { Id = 0x200, Name = "CustomMsg", Dlc = 8 };
            customMsg.Signals["IntelSig"] = new DbcSignal
            {
                Name = "IntelSig",
                StartBit = 0,
                Length = 16,
                ByteOrder = ByteOrder.Intel,
                IsSigned = false,
                Factor = 1.0,
                Offset = 0.0,
                Unit = "unit"
            };
            customMsg.Signals["MotorolaSig"] = new DbcSignal
            {
                Name = "MotorolaSig",
                StartBit = 23,
                Length = 16,
                ByteOrder = ByteOrder.Motorola,
                IsSigned = true,
                Factor = 0.1,
                Offset = 0.0,
                Unit = "V"
            };

            byte[] customBytes = DbcCanHelper.EncodeMessage(customMsg, new Dictionary<string, double>
            {
                { "IntelSig", 4660 },     // 0x1234 -> 小端字节序为 34 12
                { "MotorolaSig", -12.3 }  // raw = -123 -> 补码 0xFF85 -> 大端字节序为 FF 85
            });
            Console.WriteLine($"\n自定义枚举测试 Payload: {BitConverter.ToString(customBytes)}");
        }
    }
}
