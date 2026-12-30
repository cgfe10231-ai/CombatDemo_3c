# 模块依赖

CombatController 保留 Player 上的 Inspector 字段、状态和逐帧调度。CombatInput 采集输入并以 unscaledTime 判断缓冲。AttackController 评估有效帧、取消窗口及冲量，DodgeController 保存方向并计算闪避速度。CharacterMotor 接收水平速度，应用重力、转向和最终位移。动作使用 deltaTime。

HitDetection 对单次挥击按 Collider 去重，通知 DummyTarget 和 HitFeedback。HitFeedback 将事件转给 HitStop 和 CameraShake，分别使用非缩放截止时间和非缩放帧间隔。CameraFollow 负责跟随。WeaponVisual 更新武器姿态，CombatDebugHUD 与 CombatDebugGizmos 读取调度状态。DemoReset 保存出生姿态，经 CharacterMotor 复位并重置木桩。

AttackData 保存每段攻击配置。CombatDemoAutoSetup 调用 CombatSceneBuilder，后者通过 CombatMaterials、CombatAttackAssets 和 CombatSceneWiring 创建资源并接线。
