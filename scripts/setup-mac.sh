#!/usr/bin/env bash
# 阶段 0 环境检查与安装（macOS，Apple 芯片）
# 用法：在项目根目录执行  bash scripts/setup-mac.sh
# 加 --install 会用 Homebrew 安装缺失的工具（.NET SDK、VS Code、Docker Desktop）
set -u
cd "$(dirname "$0")/.."

INSTALL=0
[ "${1:-}" = "--install" ] && INSTALL=1
ok()   { printf "  \033[32m✔\033[0m %s\n" "$1"; }
miss() { printf "  \033[31m✘\033[0m %s\n" "$1"; }

echo "== 1. 工具检查 =="
check() { # 名称 命令 brew-cask
  if command -v "$2" >/dev/null 2>&1; then ok "${1}：$($2 --version 2>/dev/null | head -1)"
  else
    miss "${1} 未安装"
    if [ $INSTALL -eq 1 ] && command -v brew >/dev/null 2>&1; then brew install --cask "$3"; fi
  fi
}
command -v brew >/dev/null 2>&1 && ok "Homebrew" || miss "Homebrew 未安装：见 https://brew.sh"
command -v git  >/dev/null 2>&1 && ok "Git：$(git --version)" || miss "Git 未安装：执行 xcode-select --install"
check ".NET SDK" dotnet dotnet-sdk
check "VS Code"  code   visual-studio-code
check "Docker"   docker docker

if command -v code >/dev/null 2>&1; then
  echo "== 2. VS Code 扩展 =="
  for ext in ms-dotnettools.csdevkit ms-azuretools.vscode-docker; do
    if code --list-extensions | grep -qi "^$ext$"; then ok "${ext}"
    elif [ $INSTALL -eq 1 ]; then code --install-extension "$ext"
    else miss "${ext}（加 --install 自动安装）"; fi
  done
fi

if command -v dotnet >/dev/null 2>&1; then
  echo "== 3. 编译与冒烟测试 =="
  dotnet build --nologo -v q && dotnet test --nologo -v q --collect:"XPlat Code Coverage" \
    && ok "编译通过、冒烟测试通过、覆盖率文件已生成" || miss "编译或测试失败，请看上方输出"
fi

if command -v docker >/dev/null 2>&1; then
  echo "== 4. 禅道 =="
  if docker info >/dev/null 2>&1; then
    docker compose up -d && ok "禅道已启动：首次初始化约 1–3 分钟，然后打开 http://localhost:8080"
  else miss "Docker Desktop 没有运行，请先打开它再重跑本脚本"; fi
fi

echo "== 5. Git =="
if [ ! -d .git ]; then
  git init -q -b main && git add . && git commit -q -m "chore: 项目骨架与环境配置（阶段 0）" && ok "已初始化 Git 仓库并完成首个提交"
else ok "Git 仓库已存在"; fi
echo "完成。剩余手动步骤见 README.md「阶段 0 清单」。"
