# 本地 WAHA 会员验证码

这是 public member app：所有会员统一使用平台指定的发送号码，不需要 CompanyCode。
发送号码按确认继续使用现有 WAHA session `waha-56h4txkr1i-wa1`。
此值来自本机 AppointmentApp 的启用通道；这里只固定使用其连接，不按公司查询。
未来号码重新配对或更换 session 时，更新 Web 的 `Waha:SessionName` 即可。

## 本地运行，不需要部署

在 `SenangMemberApp` 目录运行：

```powershell
$env:Waha__BaseUrl = 'http://127.0.0.1:3000'
$env:Waha__ApiKey = '<与 AppointmentApp 相同的 WAHA API Key>'
dotnet run --project SenangMemberApp.Web --launch-profile http
```

浏览器打开 `http://localhost:5012/register` 或 `http://localhost:5012/reset-password`。
Web 开发环境支持 HTTP；正式环境保留 HTTPS 跳转。真实发送需要 WAHA 可访问、
API Key 正确，而且该 session 已连接并处于 WORKING 状态。
若 WAHA 位于其他主机，`Waha__BaseUrl` 要改成该服务实际地址。
不要把真实 API Key 提交到代码仓库。

也支持用环境变量 `SENANGMEMBER_PROTECTED_SETTINGS_PATH` 指向外部 JSON 配置。
AppointmentApp 的 IIS 配置引用
`C:\ProgramData\SenangMember\secrets\appointmentapp-production.json`。
当前账户无法读取这个受保护文件，因此本次没有复制密钥或完成真实 WhatsApp 发送验证。
如果复用该文件，运行本地 Web 的账户必须拥有读取权限；本次没有更改文件权限。

## 本地手机 App

先运行上面的本地 Web，再以 Debug 启动 MAUI：

- Windows：默认请求 `http://localhost:5012/`。
- Android 模拟器：默认请求 `http://10.0.2.2:5012/`（电脑的后端）。
- Android 真机：电脑和手机接入同一局域网，将
  `SenangMemberApp/member-verification.json` 的 `BaseUrl` 填成
  `http://<电脑局域网IP>:5012/`。Windows 防火墙需允许该开发端口。

Debug 构建仅允许 HTTP loopback 或私有 IPv4 地址；Android 仅在 Debug 开启明文请求。
Release 构建必须配置 HTTPS 后端。iOS/MacCatalyst 本次没有验证。
JSON 里只放会员后端地址，不放 WAHA 地址或 WAHA API Key。
该地址也可以由启动配置 `MemberVerification:BaseUrl` 覆盖。

## 已托管后端的 HTTPS 证书

当前手机后端为 `https://60.49.248.21:1234/`。
服务器证书名称为 `DESKTOP-FIUT02I`，标准 HTTPS 名称验证会失败。
`SenangMemberApp/member-verification.json` 的 `CertificateSha256` 显式信任当前证书，
Debug 与 Release 均读取该设置；这个值是公开证书指纹，不是 WAHA 密钥。

额外信任仅适用于配置的 HTTPS 主机和端口，要求 SHA256 指纹完全一致且证书在有效期内。
其他证书、其他主机/端口和过期证书仍被拒绝；正常有效的 HTTPS 证书也能使用。
旧的 `DebugCertificateSha256` 仅保留作 Debug 配置兼容。
服务器换证书时，应同时更新这个指纹并重新打包 App。
长期使用可改为域名及系统信任的有效证书，避免依赖这张机器证书。

验证码接口的 JSON 已改为源生成元数据，适用于 Release 裁剪/AOT。

## 流程

注册/重设密码页面通过 `IMemberVerificationService` 请求验证码。
Web 直接调用后端服务；MAUI 调用 Web 的：

- `POST /api/member-verification/send`：`{ "phone": "6012...", "purpose": "registration" }`
  或 `purpose: "password-reset"`，返回 `challengeId` 和 `resendAfterSeconds`。
- `POST /api/member-verification/verify`：`{ "challengeId": "...", "code": "123456" }`，
  返回 `{ "verified": true/false }`。

后端生成并校验验证码，使用 `POST /api/sendText`、`X-Api-Key` 和
`session / chatId / text` 调用 WAHA；公开 App 不持有 WAHA 密钥，也不生成验证码。
有效期 5 分钟、同号码重发间隔 60 秒、最多错误 5 次、成功后即失效。
每 IP API 请求限制为 20 次/分钟，发送服务整体限制为 30 次/分钟。
验证码暂存在单个 Web 进程内，重启后失效；多实例运行需改成共享存储。

## 验证结果与现有边界

```powershell
dotnet run --project tests/WahaContractChecks/WahaContractChecks.csproj
dotnet build SenangMemberApp.Web/SenangMemberApp.Web.csproj
```

39 项契约检查在 Release 配置通过，包括证书指纹、主机、端口和有效期检查。
已通过 Release 客户端连接线上校验接口（提交不存在的 challenge，返回 false），
并验证关闭反射序列化后仍可收发 JSON；没有发送真实 WhatsApp 验证码。
Android ARM64 的独立 Debug APK 已编译，用户已确认可运行；Release APK 已完成编译。
iOS/MacCatalyst 平台构建本次未验证。

本次没有部署或更改 AppointmentApp、数据库、WAHA 号码及 session 状态。
现有注册账号 API 未新增服务端的验证码凭证强制校验；本次接入的是 App 的验证码流程。
原重设密码页面仅验证后显示成功并跳转，未调用实际更新密码 API；这个原有功能缺口仍需另行补全。


## iOS / TestFlight 验证码连接（2026-11-03）

iOS 验证码客户端在配置证书指纹时显式使用托管 SocketsHttpHandler，
保持原有证书有效期及 SHA256 校验。处理器只接受配置的 HTTPS 主机和端口，
并禁止自动跟随重定向，避免把该服务器的指纹信任带到其他地址。
Android 验证码处理器维持原来的配置。
这是一项兼容性调整；当前尚未通过 TestFlight 真机确认原故障根因或修复结果。

更新后的源码需要在具备 iOS 编译环境的 Mac／配对 Mac 上重新打包。
确认 MAUI 项目的 member-verification.json 仍是已部署的会员 Web 地址和对应指纹。
上传 TestFlight 前，将 ApplicationVersion 改为比已上传的最新 build 更大的整数；
当前源码为 6，只有当 App Store Connect 最新 build 也是 6 时才使用 7。
安装 TestFlight 中的新 build 后，再测试 Register 发送验证码。
这些源文件的更新不会自动更新已经上传的 IPA。

验证记录：本机 Release 检查通过 6 项，包括真实服务器的无效 challenge 校验、
错误 scheme/host/port 拒绝、错误证书指纹拒绝及 HTTPS 重定向不跟随。
没有发送验证码或提交注册。该结果仅验证 Windows 上的托管客户端逻辑，
不能替代 iOS 编译和 TestFlight 真机测试。
