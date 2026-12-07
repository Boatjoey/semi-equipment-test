#!/usr/bin/env bash
# 运行全部测试并生成覆盖率报告（行 / 分支覆盖率）
# 用法：bash scripts/coverage.sh
set -u
cd "$(dirname "$0")/.."

rm -rf TestResults coveragereport
dotnet test --nologo --collect:"XPlat Code Coverage" --settings coverlet.runsettings --results-directory TestResults \
  --logger "trx;LogFileName=results.trx"
test_status=$?   # 有失败用例时非 0，仍继续生成报告

export PATH="$PATH:$HOME/.dotnet/tools"
if ! command -v reportgenerator >/dev/null 2>&1; then
  dotnet tool install -g dotnet-reportgenerator-globaltool
fi

# 只取第一层目录：trx 日志会在 In/ 下再复制一份，避免重复统计
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" -targetdir:coveragereport \
  -reporttypes:"Html;TextSummary" >/dev/null
echo
echo "================ 覆盖率摘要 ================"
cat coveragereport/Summary.txt | head -20
echo "============================================"
echo "详细报告：open coveragereport/index.html"
[ $test_status -ne 0 ] && echo "注意：有失败的测试（预期内——它们就是要找的缺陷）。"
exit 0
