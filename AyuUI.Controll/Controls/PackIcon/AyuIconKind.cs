using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AyuUI.Controll.Controls.PackIcon
{
    public enum AyuIconKind
    {
        None = 0,

        // ================= 1. 基础按钮与导航操作 (30个) =================
        Add, Plus, Minus, Close, Check, CheckCircle, CloseCircle, Info, Warning, Error,
        Question, Search, ZoomIn, ZoomOut, Refresh, Sync, Filter, SortAsc, SortDesc, Settings,
        Menu, MoreVertical, MoreHorizontal, ArrowUp, ArrowDown, ArrowLeft, ArrowRight, ChevronUp, ChevronDown, Home,

        // ================= 2. 编辑与文本操作 (20个) =================
        Edit, Delete, Trash, Copy, Cut, Paste, Undo, Redo, Save, SaveAll,
        Bold, Italic, Underline, AlignLeft, AlignCenter, AlignRight, Link, Unlink, Eye, EyeOff,

        // ================= 3. 文件与文档操作 (25个) =================
        File, FileAdd, FileRemove, FileText, FileCode, FileXml, FileJson, FileExcel, FileWord, FilePdf,
        FileImage, FileZip, Folder, FolderOpen, FolderAdd, FolderRemove, Download, Upload, Import, Export,
        Print, Share, Attachment, Cloud, CloudUpload,

        // ================= 4. 用户、权限与系统管理 (20个) =================
        User, UserAdd, UserRemove, UserEdit, UserCheck, Users, UserGroup, Role, Shield, ShieldCheck,
        Lock, Unlock, Key, Password, Login, Logout, Bell, Mail, Message, Calendar,

        // ================= 5. 电脑、硬件与工业设备操作 (25个) =================
        Desktop, Laptop, Server, Database, HardDrive, Memory, Cpu, Network, Wifi, WifiOff,
        Bluetooth, Usb, SerialPort, Camera, Video, Play, Pause, Stop, Record, Power,
        Restart, Sleep, Terminal, Bug, Chip,SideMenu, VisualStudio,AI,
        // --- 品牌 APP / 软件 ---
        WeChat,
        QQ,
        Steam,
        TikTok,
        JD,
        Taobao,
        UnionPay,
        GitHub,

        // --- 视觉软件 ---
        VisionInspection, // 检测
        VisionMeasure,    // 测量
        VisionCalibrate,  // 标定

        // --- 半导体工艺 ---
        SemiMetrology,    // 量测装备
        SemiCMP,          // 抛光
        SemiGrinding,     // 研磨
        SemiDeposition,   // 沉积
        SemiEtching,      // 刻蚀
        SemiCleaning      // 清洗
    }
}
