# Air-BLE

Windows 桌面蓝牙监控工具 · Air 5.3

用电脑的低功耗蓝牙读取米家智能温湿度计 3 Pro 和酷态科 10 Ultra。独立社区项目，与厂商无隶属关系。

| 设备 | 广播产品字段（原始字节） | 功能 |
| --- | --- | --- |
| 米家智能温湿度计 3 Pro | B9 9A | 温度、湿度、CO₂、电量、主动读取、设备小时记录增量同步 |
| 酷态科 10 Ultra | 0E 66 | C1、C2、C3、A 端口电压、电流、功率及总功率 |

## 下载

[下载 Air-BLE 5.3 Windows x64 压缩包](https://github.com/xzd11/Air-BLE/raw/main/downloads/Air-BLE-5.3-Windows.zip) · 解压后运行 Air-BLE.exe

ZIP SHA-256：`E6FEFB4F0A67CD2D0AF7E917108F6DE180F853E3C9FD277D099360C0EB3D81E0`

## 使用

### 获取 Token 和 BindKey

可使用第三方开源工具 [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor)。Windows 用户可在项目的 **Windows** 小节下载 `token_extractor.exe`。按工具提示登录自己的米家账号，选择与米家 App 一致的服务器区域（中国大陆选 `cn`），再按设备名称核对结果。

- **3 Pro**：将 32 位 BLE Key 填入 BindKey 栏，另将 24 位 Token 填入 3 Pro 直连栏。
- **10 Ultra**：将该设备自己的 24 位 Token 填入 10 Ultra 直连栏。

请勿将工具输出、登录凭据或包含密钥的截图发到公开讨论区。

### 连接设备

1. 在 Windows 10/11 x64 上启用 BLE。将程序放在有写入权限的独立文件夹，退出旧版本再启动。
2. 打开右上角「设置」，填写对应设备的密钥，每填一项点击一次「加密保存」。
3. 唤醒设备，等待收到广播。点击指标卡切换曲线。历史同步从首个缺口或下一条索引开始，按住 Shift 点击可全量同步。电量仅来自本机采样。
4. 可在设置中切换主题或开启当前用户登录自启动。升级后检查启动项是否指向新版。

## 构建

在项目根目录用 PowerShell 运行：

    .\build.ps1

使用系统 .NET Framework 4.x 的 64 位 C# 编译器和 Windows WinMetadata，输出 dist/Air-BLE.exe。也可从成功的 GitHub Actions 构建中下载 Air-BLE-Windows。构建文件未签名。

## 限制和隐私

- 按产品字段自动匹配，未固定电脑、蓝牙地址或账号。当前适合每种型号各一台。多台同款同时在附近可能选错设备，数据也未按设备隔离。换设备请另存或备份原目录。
- 不同固件及不同蓝牙适配器的兼容性尚未充分验证。同步依赖设备保留的记录和索引行为，无法恢复设备已丢弃的数据。
- 凭据通过 Windows DPAPI 按当前账户保护，存于 %LOCALAPPDATA%\BlackholeAir\Keys。与旧版共用密钥目录和 BlackholeAir 启动项。
- 采样 CSV、原始历史包、主题和诊断日志保存在程序目录。不要上传这些文件、密钥、Token 或未脱敏的截图。反馈问题请提供系统版本、设备型号、固件版本和脱敏错误。
