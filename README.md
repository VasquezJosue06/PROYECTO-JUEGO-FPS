# Mercs vs. Machines

- [Jugar en Unity Play](https://play.unity.com/en/games/4509dfd5-1020-4d31-b26a-70de57d06980/mercs-vs-machines)
- [Descargar la versión de Windows (.zip) en Google Drive](https://drive.google.com/file/d/1e9eWYCWjhoRRxIDYElBx8Ie20Zj60PNZ/view?usp=drive_link)

Para jugar en Windows, extrae todo el archivo ZIP y abre el ejecutable `.exe` desde la carpeta extraída. Mantén el ejecutable junto a los demás archivos del juego.

**Mercs vs. Machines** es un FPS 3D para PC desarrollado en Unity 6. Elige Scout o Heavy, combate robots y cumple los objetivos de cuatro misiones.

## Estado de los requisitos del GDD

| Requisito | Estado actual |
|---|---|
| Movimiento y salto | **Implementado.** Scout se mueve a 7,5 unidades/s y Heavy a 5,75. El movimiento diagonal se normaliza y Scout tiene un salto aéreo. |
| Cámara y cursor | **Implementado.** La sensibilidad base es de 0,12 grados por píxel. Si el navegador deniega la captura del ratón, la cámara sigue girando cerca de cualquiera de los bordes visibles. |
| Disparo, munición y recarga | **Implementado.** Las armas tienen cargador, efectos y recarga; la cadencia y duración varían según el arma. |
| Salud, HUD y pantalla de muerte | **Implementado.** La barra de vida muestra el porcentaje de salud. Hay efectos al recibir daño y un menú de derrota. |
| Robot con patrulla, persecución y ataque | **Implementado con ajustes.** Los robots usan NavMesh, buscan rutas laterales y cambian de posición si un aliado les tapa el tiro. Los proyectiles enemigos no dañan a otros robots. Al recibir un disparo, el robot y sus aliados cercanos entran en alerta de inmediato. |
| Dosier y objetivos de misión | **Implementado con ajustes.** El dosier se recoge automáticamente al acercarse y se entrega en extracción. Deja un rastro cada 3 segundos mientras los robots pierden de vista al portador. La persecución directa borra el rastro. |
| Dos ambientes con efectos y medidas definidos | **No implementado según el GDD.** Los cuatro mapas tienen rutas y espacios de combate propios. Los efectos especiales de ambiente descritos en el GDD quedan pendientes. |
| Campaña de cuatro misiones y dificultad progresiva | **Implementado.** Se puede elegir cualquiera de las cuatro misiones o avanzar desde la pantalla de victoria. La siguiente misión muestra su introducción y pantalla de carga. La dificultad se adapta al progreso y a las muertes. |
| Puntuación, cronómetro y resumen de misión | **Implementado parcialmente.** El HUD muestra el tiempo y el puntaje. La victoria muestra el desglose, con un bono rápido por terminar en 2:30 o menos, con un límite de 2:50 en Dustbowl. Cada muerte se guarda por mapa y resta 500 puntos al ganar. Al reintentar, el cronómetro y el puntaje vuelven a cero. El puntaje tiene un mínimo de 0. La pantalla de victoria muestra el total de la racha y el selector guarda el último puntaje y el récord por misión. Los créditos incluyen un resumen global persistente. |
| Pagos o contribuciones del modelo F2P | **Excluido.** El GDD deja este sistema fuera del proyecto por alcance y complejidad. |

## Controles y opciones

**Cómo jugar** muestra los controles principales y las teclas que hayas reasignado.

| Acción | Control predeterminado |
|---|---|
| Moverse | W, A, S, D |
| Saltar | Espacio |
| Mirar y apuntar | Ratón o flechas |
| Disparar | Clic izquierdo o Ctrl |
| Recargar | R |
| Cambiar de arma | 1, 2 o rueda del ratón |
| Volver al arma anterior | Q |

En WebGL, haz clic en el juego para capturar el cursor. Si el navegador rechaza la captura, acerca el cursor a cualquiera de los cuatro bordes para seguir moviendo la cámara. El clic central reintenta la captura.

El menú **Opciones** permite elegir pantalla completa o ventana, ajustar el volumen y la sensibilidad, invertir el eje Y y cambiar el campo de visión vertical de **90° a 120°**. En las misiones, el FOV predeterminado es **100°**. Las teclas de movimiento y combate se pueden reasignar. El ratón y las flechas siguen controlando la cámara.

### Modo experimental

| Opción | Efecto | Ajuste al completar la misión |
|---|---|---:|
| Cambiar personaje | F1 selecciona Scout y F2 selecciona Heavy. Se conservan los porcentajes de vida y munición. | −500 puntos |
| Modo dios | Invulnerabilidad, munición infinita y saltos aéreos ilimitados. | −1000 puntos |
| Modo demonio | Robots más agresivos y oleadas sin límite desde los cinco segundos de misión. | +2000 puntos |
| Munición infinita | Disparos sin gastar munición. | −500 puntos |
| Regeneración de vida | Recupera un 5 % de salud por segundo tras tres segundos sin recibir daño. | −250 puntos |

Los ajustes se acumulan si las casillas correspondientes están activadas al iniciar la misión. El desglose de victoria muestra cada ajuste y el puntaje final tiene un mínimo de 0.

## Combate y refuerzos

Las cajas de salud y munición son un 50 % más grandes. El área de recogida mide el doble que el modelo de la caja.

El límite normal es de **20 robots activos**. Los más lejanos quedan en reserva cuando se supera el límite. Al avanzar, el juego prioriza activar enemigos en la zona hacia la que se mueve el jugador y puede devolver al equipo de reserva a un robot lejano fuera de su vista. El modo demonio elimina el límite y usa las cajas de refuerzos o las posiciones iniciales de los robots en los mapas sin cajas.

## Créditos y récords

Los créditos se abren desde **Opciones** o desde la pantalla de victoria de **Aserradero**. Se pueden recorrer con la rueda del ratón o con la barra lateral. El resumen global guarda las bajas, muertes y tiempo acumulados entre sesiones, y muestra el **mejor puntaje de cada misión jugada**. El total de récords suma esas mejores marcas.

Los récords de versiones anteriores siguen disponibles. Las bajas, muertes y tiempos acumulados empiezan a registrarse con esta actualización. **Resetear puntajes** borra los récords y los últimos puntajes previa confirmación.

## Escenas incluidas en la compilación

El selector ofrece **2Fort**, **Dustbowl**, **Pasarelas** y **Aserradero**. Las cuatro misiones están habilitadas en la lista de compilación junto con el menú principal y la escena de prueba.

- **2Fort.** Elimina 25 robots y entrega 2 dosieres en la extracción.
- **Dustbowl.** Elimina 50 robots y llega a la extracción. Se reasignaron texturas faltantes y se ocultaron los volúmenes auxiliares y el material amarillo de activación.
- **Pasarelas.** Entrega 4 dosieres y elimina los refuerzos que se suman al objetivo.
- **Aserradero.** Entrega 1 dosier y elimina los refuerzos que se suman al objetivo.

En Pasarelas y Aserradero, la introducción explica la recompensa por cada robot eliminado. Las cajas de refuerzos se activan al recoger el dosier asociado. El intervalo y la cantidad por tanda se configuran por caja. En modo normal, cada refuerzo generado suma una baja exigida. Las oleadas del modo demonio no aumentan ese requisito. Los dosieres entregados quedan ocultos.

## Cómo abrir y compilar en Windows

1. Instala **Unity 6000.3.22f1** desde Unity Hub. Añade el módulo **Windows Build Support** si no está instalado.
2. Abre la carpeta raíz del proyecto, donde están `Assets`, `Packages` y `ProjectSettings`, y espera a que Unity importe los recursos.
3. En Unity, abre **File > Build Profiles** (o **File > Build Settings**, según la interfaz) y selecciona **Windows**.
4. Confirma que **Menú Principal** y las cuatro escenas de misión estén habilitadas. Mantén **Escena de prueba** solo si quieres incluirla.
5. Pulsa **Build** y guarda el resultado en `Ejecutable/`. Conserva juntos el archivo `.exe` y todos los archivos y carpetas que Unity genere a su lado.

## Aclaraciones

La carpeta `Assets/maps/Textures/` se excluye del repositorio por su tamaño y no está incluida en esta copia. Por ello, al abrir el proyecto sin esas texturas, algunos materiales del mapa pueden verse distintos o incompletos. Las descargas jugables están enlazadas al inicio.

**Documento de referencia:** GDD, *Mercs vs. Machines*, Evaluación 1 (INACAP 2026-2). Los estados reflejan el proyecto actual; “pendiente” o “parcial” indica que la función no cubre por completo los valores y el alcance descritos en el GDD.
