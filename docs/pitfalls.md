# 解析与解压的坑

## chunk 大小不含魔数

`InnoDataEntry.Size`（Inno 的 `ChunkCompressedSize`）是魔数 `zlb\x1a` 之后的字节数，含加密 salt，不含魔数本身。读取范围应为 `Size`，不能再减 4。

少读 4 字节对压缩 chunk 往往不暴露（解码器按输出量停止，或刚好在尾部截断处容错），但 stored chunk 会直接少 4 字节。只有官方样本做回归时发现不了：官方安装包几乎不含 stored chunk。

## LZMA1 输入尾部：只解一个符号

输入余量不足 `RequiredInputMax` 时，先用 `TryDummy` 预览一个符号，再实际解码。实际解码必须限定为恰好一个符号（`bufLimit = _inPos`，`DecodeReal` 是 do-while）。若给 `_inLen`，循环会继续解后续符号，"实际消耗 == 预览消耗"的校验失败并整体回滚，导致 chunk 最后一个文件不完整。

是否触发取决于压缩流末尾剩余多少字节，所以同一个 bug 会随读取上限的微小变化时隐时现。

## 5.2.1–5.3.9 头部的 SignedUninstaller 字段

这一区间的 `TSetupHeader` 比前后版本多三个字段，漏读会让后续所有计数字段错位：

- `CompiledCodeText` 之前的字符串 `SignedUninstallerSignature`；
- `ArchitecturesInstallIn64BitMode` 之后的 `SignedUninstallerOrigSize`、`SignedUninstallerHdrChecksum`（各 4 字节）。

5.3.10 起它们被移除。排查头部错位时，把解压后的头块按"长度前缀字符串"逐个打印，对照 innounp 的 `StructXXXX.pas` 数字段，比读代码快。
