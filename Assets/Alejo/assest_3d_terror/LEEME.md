# assest_3d_terror: assets de la funeraria (cartoon-terror)

Son 10 props low-poly hechos con la paleta **Sephia**: #F0C48A, #BE9A70, #4E3D31, #13100D y #372920.

| # | Asset | Piso | Triángulos |
|---|-------|------|-----------|
| 1 | Horno crematorio (la puerta es una cara con ojos y una boca de fuego que brillan) | 1 | 808 |
| 2 | Mesa de necropsia con cuerpo cubierto, etiqueta en el pie y bandeja de herramientas | 1 | 828 |
| 3 | Cámara de morgue de 6 gavetas, con una abierta y el cuerpo afuera | 1 | 1.164 |
| 4 | Ataúd entreabierto sobre catafalco (por la rendija se asoman ojos que brillan) | 2 | 836 |
| 5 | Banca de capilla, hundida en el centro, con reclinatorio | 2 | 548 |
| 6 | Candelabro de 3 cirios con llamas que brillan y tallo torcido | 2 | 1.052 |
| 7 | Corona fúnebre con flores marchitas, sobre un atril | 2 | 1.260 |
| 8 | Banco de carpintero con tapa de ataúd en construcción, serrucho, martillo, prensa y tablas | 3 | 792 |
| 9 | Urna de cenizas sobre pedestal, con una grieta que brilla | 1/2 | 664 |
| 10 | Reloj de péndulo inclinado, detenido en las 13:00 | 4 | 876 |

**Total: 8.828 triángulos para los 10 assets.**

## Por qué rinden bien (objetivo de 60 fps o más)
- Los 10 assets comparten **un solo material** (`M_Terror_Paleta`) con una textura de 128×16 px. Así Unity puede agruparlos al dibujar: SRP Batcher, batching estático y GPU instancing.
- Cada asset es **una sola malla**, es decir, una draw call.
- La emisión (fuego, velas y ojos) viene de una textura aparte. Con Bloom en el Volume se ve el brillo sin gastar luces en tiempo real.
- Cada prefab trae un **BoxCollider** sencillo en lugar de un MeshCollider, y flags estáticos para horneado de luz y occlusion culling.

## Carpetas
- `FBX/`: los modelos que usa Unity.
- `Texturas/`: paleta y emisión. Se importan sin filtro ni compresión.
- `Prefabs/` y `Materiales/`: Unity los crea solos la primera vez que abre el proyecto. También se pueden crear desde el menú **Caricaturas Siniestras > Crear prefabs funeraria**.
- `Blender~/`: los archivos .blend, uno por asset más `Funeraria_Todos_los_Assets.blend`. Unity **ignora** las carpetas que terminan en `~`, así que no las importa.
  - `crear_assets_funeraria.py` vuelve a generar todo. En Blender: pestaña Scripting > Open > Run Script.

## Exportar de nuevo desde Blender (si editas un asset)
File > Export > FBX, con estas opciones: Selected Objects, Apply Scalings: **FBX All**, Forward: **-Z**, Up: **Y**, **Apply Transform** activado.

---

# Escenario de la funeraria (materiales, decoración y ambiente)

## Cómo aplicarlo
En Unity, menú **Caricaturas Siniestras > Funeraria > Hacer todo (1 a 4)**. Si prefieres hacerlo por partes:
1. **Crear materiales del escenario**: crea 12 materiales cartoon (pisos, muros, techo y alfombra) y 8 colores planos de la paleta.
2. **Aplicar materiales al mapa**: asigna material cara por cara en las mallas de ProBuilder, según el piso, el cuarto y si la cara es suelo, muro o techo. Las UV van en coordenadas de mundo, así que el tileado es igual en todo el mapa (piso: 2 m; muro: 2 m de ancho x 4 m de alto, con el friso pegado al suelo).
3. **Decorar mapa**: coloca 173 objetos, 39 luces cálidas y 10 alfombras en `Decoracion_Funeraria`, `Luces_Funeraria` y `Alfombras_Funeraria`, agrupados por piso y por cuarto.
4. **Ambiente**: aplica niebla, luz ambiente sepia y post-proceso (Bloom, viñeta, tono sepia, ACES y grano) en `Ambiente_PostProceso`.

Todo se puede deshacer con **Ctrl+Z**. Antes de cada paso se guarda una copia de la escena en `_Respaldo_Limpieza/Escenas/`.
**Quitar decoración** borra solo lo que agrega el paso 3.

## Materiales por piso
| Piso | Suelo | Muros |
|---|---|---|
| 4 · Oficinas | Baldosa beige | Yeso agrietado con friso de madera |
| 3 · Taller | Tablas rústicas con aserrín | Tablón crudo |
| 2 · Velación | Tablón oscuro + alfombras en los pasillos de las capillas | Papel tapiz de rayas con friso |
| 1 · Crematorio | Piedra con hollín; damero en morgue y necropsias | Ladrillo con hollín en zona de hornos; azulejo manchado en morgue y consultorios |

Las 24 texturas de `Texturas/Escenario` pesan unos 0,8 MB en total. Las de antes ocupaban unos 150 MB.

## Ajustes a mano
- La posición de cada objeto está en `Datos/decoracion_funeraria.json`. Puedes editarlo y volver a ejecutar el paso 3, o simplemente mover los objetos en la escena.
- Para cambiar el material de una cara puntual usa el Material Editor de ProBuilder. Los materiales están en `Materiales/Escenario`.
- Los muebles de oficina se recolorean con la paleta solo en esta escena (se cambian los materiales de la instancia). Los FBX originales no se modifican.

---

# Segunda tanda: lámparas, plantas, cuadros, techo y más luz

## Assets nuevos (FBX + .blend)
| # | Asset | Tris | Notas |
|---|---|---|---|
| 11 | Lámpara colgante | 788 | El pivote está ARRIBA (se cuelga del techo). Trae su luz (14, alcance 11 m) y una arañita colgando. |
| 12 | Lámpara de pasillo (aplique) | 512 | El pivote está en la placa, con la espalda contra el muro. Trae su luz (7, alcance 7 m). |
| 13 | Planta marchita | 1.052 | En maceta tipo urna. |
| 14 | Helecho sepia | 980 | En maceta cuadrada. |
| 15 | Cuadro torcido | 580 | Marco + lienzo. Hay 6 prefabs, `P_15_Cuadro_01` a `_06`, uno por pintura. |

Las lámparas y los cuadros no tienen collider ni proyectan sombra (para ahorrar).

## Cuadros del gato reportero (Texturas/Cuadros)
1. El último reportaje · 2. Ronda de medianoche · 3. ¿Quién anda ahí? · 4. In Memoriam · 5. El reportero eterno · 6. El horno sonríe

## Techo del piso 4 (paso 5, ProBuilder)
Son 20 piezas ProBuilder editables dentro de `Techo_Piso4`: losa con cornisa, molduras oscuras, dos tejados a cuatro aguas, torre central con su propio tejado, letreros "FUNERARIA" al norte y al sur, pilastras en las esquinas y chimenea.

## Más luz
- 51 lámparas colgantes (una o dos por cuarto y tres por pasillo) y 20 apliques en pasillos, halls y llegadas de escalera.
- La luz ambiente sube de 0,20 a 0,36, la niebla es más suave y la exposición del post-proceso sube a +0,45.
- En el menú **Funeraria** hay dos opciones: **Iluminación: subir brillo 25%** y **bajar brillo 20%**. Escalan todas las luces de la funeraria a la vez y se deshacen con Ctrl+Z.

---

# Tercera tanda: ventanas con cortinas

## Assets nuevos (FBX + .blend)
Son dos diseños, cada uno exportado en los anchos exactos de los vanos de la escena para que nada se estire.

| # | Asset | Anchos | Tris | Notas |
|---|---|---|---|---|
| 16 | Ventana grande | 3.10 · 4.20 · 5.05 · 5.40 m (alto 2.2 m) | 1.884 a 2.244 | **Sin vidrio**: solo marco, parteluces y travesaño; el cristal es el de la escena (`Material_cristal`). Telaraña con arañita de ojos que brillan en la esquina. Cortinas de terciopelo hasta el piso con pliegues en dos tonos, dobladillo rasgado y amarre con borla. Cenefa de festones con borlas y calaverita al centro. Barra negra con puntas de lanza. Alféizar con ménsulas. |
| 17 | Ventana alargada | 3.75 · 4.25 m (alto 1.1 m) | 1.464 a 1.596 | **Sin vidrio**: misma estructura que la grande (marco, parteluces y travesaño); el cristal es el de la escena. Cenefa con flecos y cortinillas recogidas. |

- **Pivote:** centro del borde inferior del vano, sobre la cara interior del muro. El frente mira hacia la habitación y el marco entra 50 cm en el muro.
- **Rendimiento:** usan el mismo material `M_Terror_Paleta` (1 draw call cada una, SRP Batcher y batching estático), no tienen collider ni proyectan sombra. No traen vidrio propio: se ve el cristal que ya está en los muros.

## Colocarlas
Menú **Caricaturas Siniestras > Funeraria > Colocar ventanas**. Pone las 22 ventanas (16 grandes y 6 alargadas) según `Datos/ventanas_funeraria.json`, agrupadas en `Ventanas_Funeraria/Piso_N`. Si algún cuadro o planta quedó delante de una ventana, lo avisa.
