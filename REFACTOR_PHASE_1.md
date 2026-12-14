# CyberDown — fase 1: organización sin cambio de jugabilidad

Esta copia conserva los scripts y sus UID byte por byte. Se mueven archivos y se actualizan las rutas de recursos en las escenas. Los namespaces se mantienen para evitar cambios de comportamiento. No incluye .git, .godot, .vs, bin ni obj. No se ha compilado ni ejecutado Godot en este entorno.

## Migración

- `src/DefenderController.cs` → `src/Gameplay/Players/DefenderController.cs`
- `src/QuarterbackController.cs` → `src/Gameplay/Players/QuarterbackController.cs`
- `src/WideReceiverController.cs` → `src/Gameplay/Players/WideReceiverController.cs`
- `src/Football.cs` → `src/Gameplay/Ball/Football.cs`
- `src/SpecialTeamsController.cs` → `src/Gameplay/SpecialTeams/SpecialTeamsController.cs`
- `src/GameRulesEngine.cs` → `src/Domain/Rules/GameRulesEngine.cs`
- `src/PlayManager.cs` → `src/Application/Match/PlayManager.cs`
- `src/FieldMarkings.cs` → `src/Presentation/Field/FieldMarkings.cs`
- `src/UI/HudController.cs` → `src/Presentation/UI/HudController.cs`
- `src/UI/TouchControls.CS` → `src/Presentation/UI/TouchControls.cs`
- `src/Playbook/PlayBookRepository.cs` → `src/Infrastructure/Repositories/PlaybookRepository.cs`
- `src/Playbook/PlayDefinition.cs` → `src/Domain/Playbook/PlayDefinition.cs`
- `scenes/Defender.tscn` → `scenes/players/Defender.tscn`
- `scenes/WideReceiver.tscn` → `scenes/players/WideReceiver.tscn`
- `scenes/Football.tscn` → `scenes/gameplay/Football.tscn`
- `scenes/MatchField.tscn` → `scenes/gameplay/MatchField.tscn`

## Validación local

Importar project.godot desde una carpeta nueva con Godot .NET compatible con el SDK 4.7.2 declarado en CyberDown.csproj. Compilar, ejecutar y probar selección de jugadas, rutas, pases manuales, catch/dive, posesión, aro, tacleos, downs, patadas, HUD y controles táctiles. No reemplazar el repositorio original sin comprobar la copia. Mantener .uid con sus scripts. El preset Android se conserva; revisar la ruta de exportación antes de usarlo.

## Próxima fase

1. Crear una geometría de campo independiente de Godot, con dimensiones y conversiones, y un recurso editable que la construya. Mantener la escala actual durante la migración; luego probar 30 unidades por yarda. Convertir rutas y posiciones de reinicio a yardas. Mantener velocidades y radios de interacción separados para balance.
2. Hacer pruebas de reglas (downs, first down, touchdown, PAT, patadas, límites). El bloque PAT fallido de ResolvePlay aparece después de un return incondicional; corregir como cambio separado. El progreso del balón y la finalización de jugadas requieren pruebas específicas.
3. Separar formación, cámara, HUD y flujo de equipos especiales de PlayManager. Extraer componentes de presentación, movimiento y recepción de los controladores a medida que los necesitemos. No crear interfaces ni clases vacías.
4. Reorganizar assets, originales y documentación una vez verificada la fase 1. La textura antigua scenes/player_cyan_sheet.png no aparece referenciada por las escenas actuales; conservar hasta validar que no se necesita.
