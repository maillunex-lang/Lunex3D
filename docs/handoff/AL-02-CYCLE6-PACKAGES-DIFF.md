# AL-02 · URP 17.3.0 · Diff для утверждения

Unity 6000.3.27f1 (672d562a42a7). Меняется только строка manifest. BOM и окончания строк сохраняются. Правка ожидает разрешения директора.

~~~diff
--- a/Packages/manifest.json
+++ b/Packages/manifest.json
@@ -35,6 +35,6 @@
                          "com.unity.modules.vr":  "1.0.0",
                          "com.unity.modules.wind":  "1.0.0",
                          "com.unity.modules.xr":  "1.0.0",
-                         "com.unity.render-pipelines.universal":  "17.0.1"
+                         "com.unity.render-pipelines.universal":  "17.3.0"
                      }
 }
~~~

| Контроль | Значение |
|---|---|
| Текущий manifest | f9af9292309d286a4029d13d57613e4806978b7e8db47599505454e8ca9f1a6b |
| Предложенный manifest | 2429f74cdb190ddffa674dee8b8499912a88174dbaea94b68b21f64cfb5e29ed |
| Текущий lock | b5c45d1ed2f97349d1057a8f59490e5e6844f2828f452c0a542997439a3a9d6d |

Lock и кэш согласованы: URP, Core и ShaderGraph 17.3.0, universal-config 17.0.3. Граф lock не содержит отсутствующих узлов. Universal-config запрашивает Core 17.0.3, но общий выбранный Core 17.3.0 поставляется текущим редактором. После разрешения применить diff, дать UPM проверить/обновить lock, повторно сравнить узлы и dependency edges, закрыть Unity и переснять digest. Lock вручную не править. Пакеты в цикле №6 не менялись.
