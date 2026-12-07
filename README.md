# 半导体机台控制软件测试（semi-equipment-test）

自建一个模拟的半导体机台控制软件（C#），在其中埋入缺陷，再用等价类划分、边界值分析、
状态迁移图设计用例，以 NUnit 参数化测试 + Coverlet 覆盖率验证，并用 Docker 部署的禅道跟踪缺陷与回归。

## 目录结构

```
SemiEquipment.sln
├─ src/EquipmentControl/          被测系统：Recipes / States / Alarms
├─ src/EquipmentConsole/          控制台模拟器（Serilog 日志输出到 logs/）
├─ tests/EquipmentControl.Tests/  NUnit 测试 + coverlet.collector
├─ docs/                          测试设计说明、测试总结（docs/private/ 放埋入缺陷清单，不提交）
├─ scripts/setup-mac.sh           环境检查 / 安装脚本
└─ docker-compose.yml             禅道
```

## 阶段 0 清单（环境准备）

1. 安装 Homebrew（已有可跳过）：https://brew.sh
2. 在本目录运行：`bash scripts/setup-mac.sh --install`
   - 安装 .NET SDK、VS Code、Docker Desktop 以及 C# Dev Kit 扩展
   - 首次安装 Docker Desktop 后需手动打开一次，然后再运行一遍：`bash scripts/setup-mac.sh`
3. 脚本会自动：编译、跑冒烟测试、启动禅道、初始化 Git
4. 打开 http://localhost:8080 完成禅道安装向导，自行设置管理员密码
5. 禅道中新建产品「机台控制软件」，模块：配方管理 / 状态机 / 报警管理 / 日志
6. 在 GitHub 新建空仓库 `semi-equipment-test`，然后：
   ```bash
   git remote add origin https://github.com/<你的用户名>/semi-equipment-test.git
   git push -u origin main
   ```

## 常用命令

```bash
dotnet build
dotnet test
dotnet run --project src/EquipmentConsole
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:Html
docker compose up -d      # 启动禅道
docker compose stop       # 停止禅道
```
