# 非官方变体的识别

部分第三方修改版 Inno Setup 改了结构布局，但签名串与官方版本相同。只看签名无法区分，靠"先按官方布局解析，失败再试下一个候选"识别。

## 机制

- 变体用 `InnoVersion.Revision = 1` 表示，对应 innounp 的 `StructXXXXr` 结构单元。数值上 5.3.9.1 < 5.3.10，`Ge`/`Lt` 比较不受影响。
- 变体登记在 `InnoVersionParser` 的 `KnownSignatures` / `KnownVersions` 平行表里：签名与官方行相同，版本 `D = 1`，紧跟在官方行之后。
  - `Parse` 取首个匹配，所以签名总是先解析成官方版本；
  - `Next` 按表顺序找下一个更大的版本，于是官方布局失败后自然轮到变体，变体再失败才轮到下一个官方版本。
- `IsAmbiguous` 读表的 `Ambiguous` 列。有变体的官方行必须标 `true`，否则解析失败时不会去试变体。
- 布局代码按 `Major.Minor.Patch` + `Revision: 1` 分支，不能只看 `Revision == 1`：6.4.0.1、7.0.0.1 等是真实的官方版本号。

新增一个"头部多 1 字节"的变体需改三处：两张表各加一行（`D = 1`，放在官方行之后），官方行的 `Ambiguous` 置 `true`，`InnoHeader` 的版本模式加上该版本。两张表必须等长且一一对应。

## 已知变体

| 版本 | 变体 | 差异 |
|---|---|---|
| 5.3.9 ANSI | ResTools（innounp `Struct5309r`） | `TSetupHeader` 在 `Options` 前多 1 字节 |
| 5.3.10 / 5.4.2 / 5.5.0 | BlackBox | 同上 |

5.3.9 Unicode 没有该变体，不要加变体行，也不要把它的 `Ambiguous` 置 `true`，否则会白白尝试后续版本。

## 局限

- 渐进解析只把 `InnoFormatException` / `InnoUnsupportedException` 当作"布局不符"。错位也可能表现为长度越界或块流损坏等其他异常，此时不会继续尝试下一个候选。
- 所有候选都失败时，报告的是最后一个候选的错误，不一定是最贴近的那个。

## 测试

没有真实样本时，可以合成 setup 数据：全零头块里没有字符串也没有条目，所以只有块长度能决定选哪种布局。见 `InnoUnpack.Tests/ExtraByteVariantTests.cs`。
