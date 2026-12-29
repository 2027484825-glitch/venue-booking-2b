# D1—D2 组内设计文档清单（持续更新）

> 本目录用于收集 D1—D2 小组交付中由组员主责的文档。卢柳妍负责汇总和确认存在，不代替主责人编写；未收到的项如实记录“未提交”。

| 文件 | 主责 | 要求 | 状态 |
|------|------|------|------|
| `er.md` | 高鑫杰 | 实体/值对象/聚合、ER 图、关系与关键字段；标注 Participants 为 JSON、不建表 | 已提交（dev 2cf21b9） |
| `rules-boundary.md` | 高鑫杰（卢柳妍主持讨论） | R1—R5 边界案例表；每条规则至少一个“预期失败”用例；双人核对 | 已提交；高鑫杰在 feature/domain-app 补 Q1—Q5/双人复核（待合并） |
| `domain-interfaces.md` | 高鑫杰 | D1 领域接口清单 | 已提交（feature/domain-app，待合并） |
| `pages.md` | 叶娴雅 | 页面清单、线框图、字段/校验/状态提示、页面流程 | 已提交（feature/web-ui，dev f5a8c7e） |
| `d1-infra-review.md` | 周子然 | D1 数据库设计、JSON 映射、迁移计划、环境验证 | 已提交（feature/infra-db，dev 451fb26） |
| `database.md` | 卢柳妍 | D2 代码基线的表/字段/索引/数据字典说明 | 已添加（D2 代码基线；周子然 D1 设计见 d1-infra-review.md） |
| `json-mapping.md` | 卢柳妍 | D2 代码基线的 Participants JSON 映射说明 | 已添加（D2 代码基线；周子然 D1 设计见 d1-infra-review.md） |
| `identity-plan.md` | 卢柳妍 | Identity 角色/测试账号/授权方案 | 已添加 |
| `admin-skeleton.md` | 卢柳妍 | Admin 区域骨架、权限与后台入口 | 已添加（已实现） |
| `permission-routes.md` | 卢柳妍 | 权限命名与路由约定 | 已添加 |
| `layer-check.md` / `layer-check-report.md` | 卢柳妍 | 分层引用检查 | 已运行，PASS 15/0/0 |

## D1 汇总约定

1. 组员把自己的文件提交到自己的功能分支，再合并到 `dev`；卢柳妍从 `dev` 汇总。
2. 文件名按上表；如需改名，先在站会说一声并同步需求说明中的引用。
3. 卢柳妍在 D1 收工会检查文件是否存在、是否与需求说明/分工表一致；缺失项记入站会行动项。
4. 不在别人的文档上直接改写；有意见写进站会纪要或代码评审，由主责人修改。
5. D1 结束时本目录可暂时只有本 README；组员文件未到齐时，不要把“未提交”写成“已完成”。
