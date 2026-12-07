# Mercs vs. Machines

- [Jugar en Unity Play](https://play.unity.com/en/games/4509dfd5-1020-4d31-b26a-70de57d06980/mercs-vs-machines)
- [Descargar la versión de Windows (.rar) en Google Drive](https://drive.google.com/file/d/1B_YwurYUtJJnFsIrDrVsxVEC9fVKux8F/view?usp=drive_link)

Para jugar en Windows, extrae todo el archivo RAR y abre el ejecutable `.exe` desde la carpeta extraída. Mantén el ejecutable junto a los demás archivos del juego.

**Mercs vs. Machines** es un FPS 3D para PC desarrollado en Unity 6. Elige Scout o Heavy, combate robots y cumple los objetivos de cuatro misiones.

## Estado de los requisitos del GDD

| Requisito | Estado actual |
|---|---|
| Movimiento y salto | **Implementado.** Scout se mueve a 7,5 unidades/s y Heavy a 5,75. El movimiento diagonal se normaliza y Scout tiene un salto aéreo. |
| Cámara y cursor | **Implementado.** La sensibilidad base es de 0,12 grados por píxel. Si el navegador deniega la captura del ratón, la cámara sigue girando cerca de los bordes laterales visibles. |
| Disparo, munición y recarga | **Implementado.** Las armas tienen cargador, efectos y recarga; la cadencia y duración varían según el arma. |
| Salud, HUD y pantalla de muerte | **Implementado.** Hay barra de vida, efectos al recibir daño y menú de muerte. El daño depende del arma o proyectil. |
| Robot con patrulla, persecución y ataque | **Implementado con ajustes.** La IA usa NavMesh y un cono de visión de 120° bloqueado por obstáculos. Tras perder al jugador, busca su última posición durante hasta 5 segundos. Las distancias, la cadencia y la velocidad siguen dependiendo de la clase. A corta distancia puede detectar por los lados o detrás si hay línea de visión. |
| Dosier y objetivos de misión | **Implementado con ajustes.** El dosier se recoge automáticamente al acercarse y se entrega en extracción. Deja un rastro cada 3 segundos mientras los robots pierden de vista al portador. La persecución directa borra el rastro. |
| Dos ambientes con efectos y medidas definidos | **No implementado según el GDD.** Los cuatro mapas tienen rutas y espacios de combate propios. Los efectos especiales de ambiente descritos en el GDD quedan pendientes. |
| Campaña de cuatro misiones y dificultad progresiva | **Implementado.** Se puede elegir cualquiera de las cuatro misiones o avanzar desde la pantalla de victoria. La siguiente misión muestra su introducción y pantalla de carga. La dificultad se adapta al progreso y a las muertes. |
| Puntuación, cronómetro y resumen de misión | **Implementado parcialmente.** El HUD muestra el tiempo y el puntaje. La victoria muestra el desglose, con un bono rápido por terminar en 2:30 o menos, con un límite de 2:50 en Dustbowl. Cada muerte se guarda por mapa y resta 500 puntos al ganar. Al reintentar, el cronómetro y el puntaje vuelven a cero. El puntaje tiene un mínimo de 0. La pantalla de victoria muestra el total acumulado de la racha y el selector guarda el último puntaje de cada misión completada. El daño recibido queda pendiente en el resumen. |
| Pagos o contribuciones del modelo F2P | **Excluido.** El GDD deja este sistema fuera del proyecto por alcance y complejidad. |

## Controles

- **W, A, S, D:** moverse · **Espacio:** saltar · **Ratón o flechas del teclado:** mirar y apuntar.
- **Clic izquierdo o Ctrl (izquierdo o derecho):** disparar · **R:** recargar.
- **1 / 2:** cambiar de arma. En WebGL, el **clic central** reintenta la captura del cursor si está libre.

## Escenas incluidas en la compilación

El selector ofrece **2Fort**, **Dustbowl**, **Pasarelas** y **Aserradero**. Las cuatro misiones están habilitadas en la lista de compilación junto con el menú principal y la escena de prueba.

- **2Fort.** Elimina 25 robots y entrega 2 dosieres en la extracción.
- **Dustbowl.** Elimina 50 robots y llega a la extracción. Se reasignaron texturas faltantes y se ocultaron los volúmenes auxiliares y el material amarillo de activación.
- **Pasarelas.** Entrega 4 dosieres y elimina los refuerzos que se suman al objetivo.
- **Aserradero.** Entrega 1 dosier y elimina los refuerzos que se suman al objetivo.

En Pasarelas y Aserradero, la introducción explica la recompensa por cada robot eliminado. Las cajas de refuerzos se activan al recoger el dosier asociado. El intervalo y la cantidad por tanda se configuran por caja. Cada refuerzo generado suma una baja exigida y los dosieres entregados quedan ocultos.

## Cómo abrir y compilar en Windows

1. Instala **Unity 6000.3.22f1** desde Unity Hub. Añade el módulo **Windows Build Support** si no está instalado.
2. Abre la carpeta raíz del proyecto, donde están `Assets`, `Packages` y `ProjectSettings`, y espera a que Unity importe los recursos.
3. En Unity, abre **File > Build Profiles** (o **File > Build Settings**, según la interfaz) y selecciona **Windows**.
4. Confirma que **Menú Principal** y las cuatro escenas de misión estén habilitadas. Mantén **Escena de prueba** solo si quieres incluirla.
5. Pulsa **Build** y guarda el resultado en `Ejecutable/`. Conserva juntos el archivo `.exe` y todos los archivos y carpetas que Unity genere a su lado.

## Aclaraciones

La carpeta `Assets/maps/Textures/` se excluye del repositorio por su tamaño y no está incluida en esta copia. Por ello, al abrir el proyecto sin esas texturas, algunos materiales del mapa pueden verse distintos o incompletos. Las descargas jugables están enlazadas al inicio.

**Documento de referencia:** GDD, *Mercs vs. Machines*, Evaluación 1 (INACAP 2026-2). Los estados reflejan el proyecto actual; “pendiente” o “parcial” indica que la función no cubre por completo los valores y el alcance descritos en el GDD.
