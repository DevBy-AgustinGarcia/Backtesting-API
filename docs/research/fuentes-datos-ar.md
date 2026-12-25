# Fuentes de datos para un backtester del inversor minorista argentino

Propósito: elegir fuentes de datos para el simulador DCA (activo en ARS/USD, dólar MEP/CCL, inflación, plazo fijo, caución) de la API de backtesting.
Fecha de la investigación: 2026-10-16.
Método: docs oficiales, OpenAPI y páginas de términos; cada endpoint marcado "verificado" se pidió con `curl` ese día y se anotó el rango y el formato devuelto. Lo que no se pudo confirmar en una fuente primaria figura como "no documentado" o "no verificado".

---

## 1. Precios diarios de CEDEARs, acciones del Merval y bonos

| Fuente | Cobertura | Desde | Formato / acceso | Costo | Licencia / términos | Rate limit | Estabilidad |
|---|---|---|---|---|---|---|---|
| data912 | Acciones AR, CEDEARs (~190 tickers), bonos soberanos; live de MEP/CCL, opciones | GGAL 2001-01-02, AAPL CEDEAR 2012-11-13, AL30/GD30 2021-09 (verificado) | JSON REST sin auth | Gratis | "Purely for educational purposes", hobby, puede darse de baja | 120 req/min por endpoint (documentado en OpenAPI) | Baja: proyecto personal anónimo |
| BYMA Open Data (`open.bymadata.com.ar`) | Panel live + histórico OHLCV diario | **Sólo ~2 años** (2024-10-16 → hoy, verificado) | JSON REST sin auth, no documentado oficialmente | Gratis | No documentado para el endpoint libre | No documentado | Media: endpoint no oficial del front de BYMA |
| BYMA Market Data APIs | Snapshot, Delay 20 min, EOD, índices | Histórico sólo mencionado para índices | API con contrato | EOD: USD 30/mes retail, 50/mes no miembros | Propiedad intelectual de BYMA, prohíbe redistribuir | No documentado | Alta |
| Rava | Histórico diario por especie (cierre, var., máx., mín.) | GGAL desde 1991 | HTML (scraping), sin CSV | Gratis | "Aviso legal" no revisado | No documentado | Media |
| Yahoo Finance `.BA` | Acciones y CEDEARs en ARS; **sin bonos** (AL30.BA → "Not Found") | GGAL.BA 2000-08 | JSON no oficial (`query1.../v8/finance/chart`) | Gratis | ToS prohíben acceso automatizado y uso comercial | No documentado | Media-baja |
| IOL API | Series históricas y "históricas ajustadas" | No documentado | REST + token, requiere cuenta IOL y solicitar acceso | Cuenta gratis; tarifas API no publicadas | T&C no revisados | No documentado | Alta (broker) |
| PPI API (`ppi-client`) | "account information to streaming market data" | No documentado | SDK Python/.NET, requiere cuenta | No documentado | No documentado | No documentado | Alta (broker) |
| Primary API / pyRofex | Market data y trades históricos (`get_trade_history`) | No verificado | REST + WS; demo gratis en reMarkets, producción vía mpi@primary.com.ar | Producción no publicado | No documentado | No documentado | Alta, pero orientada a trading |

Notas por fuente:

- **data912**: los endpoints `/historical/{stocks|cedears|bonds}/{ticker}` devuelven `[{date,o,h,l,c,v,dr,sa}]`; verificados para GGAL (6304 filas), AAPL CEDEAR (3382), AL30 (1240), AL30D (1235), GD30. El OpenAPI (`https://data912.com/openapi.json`) declara "Endpoint rate limit 120 req/min" y la descripción "Purely for educational purposes API... If it ends up causing too much trouble, I'll take it down". La home dice que el dato "doesn't belong to anyone": **no hay licencia real**. Observaciones propias:
  - El CEDEAR AAPL **parece ajustado por cambio de ratio** (precios no redondos en 2024-01, sin salto el 2024-01-24, y 2020-01-02 = 281,3 contra 562,6 en Yahoo, la mitad). El ajuste **no está documentado**.
  - Hay ticks erróneos: AL30D el 2021-11-04 da un MEP implícito −99,9%. Hace falta un filtro de outliers.
  - Bonos sólo desde 2021-09 (AL30 cotiza desde 2020-09).
- **BYMA Open Data**: `.../bymadata/free/chart/historical-series/history?symbol=GGAL%2024HS&resolution=D&from=..&to=..` responde en formato TradingView (`{s,t,o,h,l,c,v}`). Pedido desde 2000, devolvió 486 velas desde 2024-10-16, o sea una ventana móvil de ~2 años, **inútil para backtests desde 2020**. Sirve como fuente de cierre reciente y para validar contra otra fuente.
- **BYMA Market Data pago** ([página oficial](https://www.byma.com.ar/en/products/data-products/market-data/apis)): planes EOD a USD 30/mes (retail) o 50/mes (no miembros). Se contrata por marketdata@byma.com.ar con contrato y disclaimer. La misma página dice que las APIs no están disponibles para retail y a la vez lista planes retail, así que hay que confirmarlo. Los usuarios finales se comprometen a "not to retransmit, disseminate or reproduce" la información.
- **Rava** ([ejemplo](https://www.rava.com/cotizaciones/historico/ggal/)): histórico paginado por año/mes, en HTML. Sirve como fallback manual o para scraping puntual. No tiene API.
- **Yahoo `.BA`**: `?period1=..&period2=..&interval=1d` devuelve diario (con `range=max` devuelve mensual). Verificado: GGAL.BA y AAPL.BA con 1656 velas 2020-01-02 → 2026-10-16. **AAPL.BA no está ajustado por cambio de ratio del CEDEAR**: cae de 25100 a 12697,5 el 2024-01-24, y `adjclose` tampoco lo corrige; sólo trae el split 4:1 de EE.UU. de 2020. Los [ToS de Yahoo](https://legal.yahoo.com/us/en/yahoo/terms/otos/index.html) prohíben "access or collect data... using any automated means" y el uso comercial.
- **IOL** ([invertironline.com/api](https://www.invertironline.com/api)): ofrece "paneles de cotizaciones (actuales, históricas e históricas ajustadas)". Requiere cuenta y pedir el acceso desde "Mi cuenta → Api", y tiene sandbox. Paths, rate limit y licencia de redistribución: **no verificados** (la doc está en api.invertironline.com y requiere login).
- **PPI** ([PyPI ppi-client](https://pypi.org/project/ppi-client/)): la documentación pública figura como "Pending". Históricos: no verificado.
- **Primary/pyRofex** ([apihub.primary.com.ar](https://apihub.primary.com.ar/), [pyRofex](https://github.com/matbarofex/pyRofex)): reMarkets es un entorno demo gratuito. Para un backtester de datos diarios es excesivo.

### Ratios de conversión de CEDEARs y ajustes

- **Fuente primaria**: Banco Comafi, emisor de la mayoría de los programas ([página de programas](https://www.comafi.com.ar/custodiaglobal/2483-Programas-Cedear.cedearnote.note.aspx)). Tiene dos XLSX con la columna "Ratio Cedear / Acción ó ADR": [acciones](https://www.comafi.com.ar/custodiaglobal/Multimedios/otros/14779.xlsx?v=192) (HEAD 200, 83 KB, Last-Modified 2026-10-01) y [ETFs](https://www.comafi.com.ar/custodiaglobal/Multimedios/otros/17061.xlsx?v=93). No descargué el contenido. Comafi publica los cambios de ratio como PDF/hecho relevante (p. ej. [11646.pdf](https://www.comafi.com.ar/custodiaglobal/Multimedios/pdfs/11646.pdf?v=3)). El XLSX tiene **sólo el ratio vigente; no hay un histórico de ratios** en formato de datos.
- **Hay cambios masivos de ratio**: noviembre 2022 (33 CEDEARs) y enero 2024 (~30), según [Bloomberg Línea](https://www.bloomberglinea.com/2022/11/21/invertir-en-wall-street-desde-argentina-el-cambio-de-ratios-en-cedears-que-tenes-que-saber/) y [Ámbito](https://www.ambito.com/finanzas/alerta-inversores-cedears-sufriran-un-cambio-abrupto-esta-semana-que-impactara-sus-cotizaciones-n5927290) (fuentes secundarias).
- **Ajuste por splits y dividendos**:
  - Yahoo aplica los eventos del subyacente pero no los cambios de ratio.
  - data912 parece aplicar los cambios de ratio, sin documentarlo.
  - IOL ofrece series "ajustadas", con criterio no verificado.
  - Para un DCA se puede **evitar depender del ajuste**: calcular el valor de la tenencia como `precio_USD_subyacente × acciones_equivalentes`, con acciones equivalentes = CEDEARs / ratio vigente en cada fecha. Si no, hay que detectar los saltos ≥ 40% y cruzarlos con una tabla manual de cambios de ratio.

---

## 2. Dólar MEP y CCL históricos

| Fuente | Series | Desde | Formato | Costo | Términos | Rate limit | Estabilidad |
|---|---|---|---|---|---|---|---|
| argentinadatos `/v1/cotizaciones/dolares/{casa}` | `bolsa` (MEP), `contadoconliqui`, `blue`, `oficial`, `mayorista`, `cripto`, `tarjeta` | MEP 2018-10-29, CCL 2013-01-02 (verificado) | JSON, sin auth | Gratis | Código MIT; "API pública, no oficial"; no cita la fuente por dataset | No documentado (detrás de Cloudflare) | Media |
| dolarapi.com | Mismas casas, **sólo cotización actual** | — | JSON | Gratis | No revisado | No documentado | Media |
| Bluelytics `/v2/evolution.json` | **Sólo Oficial y Blue** | 2011-01-03 (verificado) | JSON | Gratis | No documentado | No documentado | Media |
| Ámbito `mercados.ambito.com/{ruta}/historico-general/{desde}/{hasta}` | `dolar/informal`, `dolar/mep` (compra/venta), `dolarrava/cl` (CCL ref.) | 2020 verificado | JSON-array con decimales "," | Gratis | Endpoint interno, sin términos | No documentado | Baja |
| BCRA Com. A 3500 (var. 5 / API cambiaria) | **Mayorista oficial, no MEP** | 2002-03-04 | JSON | Gratis | Oficial | No documentado | Alta |
| Implícito con bonos (AL30/AL30D, GD30/GD30D) | MEP = precio ARS / precio USD (CCL con la especie "C") | Depende de la fuente de bonos (data912: 2021-09) | Cálculo propio | — | El de la fuente de precios | — | Alta si la fuente de bonos es buena |

Notas:

- **argentinadatos**: el formato es `[{casa, compra, venta, fecha}]`. MEP: 2910 filas, 2018-10-29 → 2026-10-16. **Incluye fines de semana** (sin huecos de un día), así que los días no hábiles parecen rellenados. Repo [enzonotario/esjs-argentina-datos-api](https://github.com/enzonotario/esjs-argentina-datos-api) con licencia MIT (aplica al código; la licencia del dato **no está documentada**). [Docs](https://argentinadatos.com/docs/).
- **Validación cruzada hecha**: el MEP implícito AL30/AL30D (cierres de data912) contra el MEP de argentinadatos, en 1235 días, tiene diferencia absoluta mediana de 0,21% y p95 de 1,32%, con un outlier por tick erróneo. Las dos fuentes son consistentes y sirven de fallback una de la otra.
- **Antes de 2018-10 no hay MEP** en argentinadatos; el CCL va desde 2013. Para un DCA "desde 2020" alcanza.
- **El A 3500 es el mayorista oficial**, no el MEP ([catálogo BCRA](https://www.bcra.gob.ar/en/central-bank-api-catalog/); también la API de Estadísticas Cambiarias `estadisticascambiarias/v1.0/Cotizaciones/USD`, verificada). Durante el cepo (2019-09 → 2025-04) la brecha con el MEP llegó a superar el 100% en los picos, así que usarlo como "dólar del inversor" sería un error grave.
- **Ámbito**: endpoints internos verificados para 2020-01. La ruta `dolarrava/mep` devolvió vacío y `dolar/mep` sí devolvió datos. Pueden cambiar sin aviso.

---

## 3. Inflación mensual (IPC INDEC)

| Fuente | Serie | Desde | Último dato al 2026-10-16 | Formato | Costo / términos | Estabilidad |
|---|---|---|---|---|---|---|
| BCRA API v4.0, var. 27 (inflación mensual %) y 28 (interanual) | IPC nacional, % mensual | 1943-03-31 | **2026-09** (1,9%) | JSON, sin auth | Gratis, oficial | Alta (versiones deprecadas con aviso) |
| datos.gob.ar Series de Tiempo, id `148.3_INIVELNAL_DICI_M_26` | IPC Nacional nivel general, índice base dic-2016=100 | 2016-12 | **2026-08** (rezago de 1 mes) | JSON/CSV, sin auth | Gratis; "Condiciones de uso" no revisadas | Alta |
| argentinadatos `/v1/finanzas/indices/inflacion` | % mensual (mismos valores que BCRA var. 27) | 1943-03-31 | 2026-09 | JSON | Gratis, no oficial | Media |
| INDEC directo | Informe técnico PDF + XLS | dic-2016 (base actual) | 2026-09 | PDF/XLS (scraping) | Oficial | Alta, pero sin API |

Notas:

- **BCRA**: `GET https://api.bcra.gob.ar/estadisticas/v4.0/monetarias/27?desde=YYYY-MM-DD&hasta=YYYY-MM-DD` devuelve `{results:[{idVariable, detalle:[{fecha, valor}]}]}` en orden descendente. Según el [manual v4.0](https://www.bcra.gob.ar/archivos/Catalogo/Content/files/pdf/principales-variables-v4.pdf), el máximo es 3000 registros por consulta. **La v3.0 ya responde HTTP 410** ("ha sido deprecado", verificado), así que hay que fijar la versión y prever migraciones. El listado de variables está paginado (1610 variables, `limit` ≤ 1000).
- **datos.gob.ar** ([docs](https://datosgobar.github.io/series-tiempo-ar-api/)): admite transformaciones en el id (`:percent_change`). Al 2026-10-16 el último dato publicado es agosto, un mes detrás del BCRA.
- **Cambio de base del IPC**: el INDEC había anunciado un IPC nuevo (ponderadores ENGHo 2017/18) desde enero de 2026. Según [iProfesional](https://www.iprofesional.com/economia/447499-ipc-e-inflacion-economia-frena-nueva-base-del-indec-y-evalua-una-nueva-encuesta-de-gastos) (fuente secundaria) se postergó. El [informe de septiembre 2026](https://www.indec.gob.ar/uploads/informesdeprensa/ipc_10_268C45A9444C.pdf) sigue con base dic-2016 (no verificado en el PDF). Si se cambia, el INDEC dijo que las series "no se pueden empalmar". Además, entre 2007 y 2015 el IPC oficial está cuestionado y la serie nacional actual empieza en dic-2016. Para DCA desde 2020 no hay problema.
- **Mitigación**: guardar las **variaciones mensuales** (no el nivel del índice) y encadenarlas localmente; así un cambio de base no rompe el cálculo.

---

## 4. Plazo fijo y caución

| Fuente | Serie | Desde | Formato | Notas |
|---|---|---|---|---|
| BCRA v4.0 var. **1190** | Tasa de depósitos a plazo fijo en pesos de **personas humanas** (% TNA) | 2010-01-04 | JSON | La mejor proxy del plazo fijo minorista; verificada (2026-10-14: 19,83%) |
| BCRA v4.0 var. 12 | Tasa de depósitos a 30 días (% TNA) | 1985-08-26 | JSON | Agregado de todos los depositantes |
| BCRA v4.0 var. 7 / 44-45 | BADLAR privados / TAMAR (TNA y TEA) | 1999 / 2024-10 | JSON | Referencia mayorista (> $1M o 1000M) |
| BCRA v4.0 var. 150 | Tasa de **pases entre terceros a 1 día** (% TNA) | 2008-01-02 | JSON | Proxy de caución a 1 día, **no es caución bursátil** |
| argentinadatos `/v1/finanzas/tasas/depositos30Dias` | Copia de BCRA var. 12 | 2000-01-03 | JSON | **Unidades inconsistentes**: fracción (0,3743) y porcentaje (39,18) mezclados entre 2024-08 y 2025-01, ya normalizados a % después |
| argentinadatos `/v1/finanzas/tasas/plazoFijo` | TNA por banco | **Sólo hoy** | JSON | Snapshot, no sirve para histórico |
| Caución bursátil BYMA | Tasa por plazo (1-30 días) | — | — | **No se encontró histórico público gratuito**; disponible en planes pagos de BYMA (no verificado) |

Notas:

- Todas las tasas del BCRA están en **% nominal anual**. Para simular un plazo fijo a 30 días renovado: `factor = 1 + TNA/100 × 30/365` en cada renovación, tomando la tasa vigente en la fecha de constitución.
- La caución no tiene serie histórica abierta verificada. Para el MVP alcanza con usar la var. 150 (pases entre terceros a 1 día) con la etiqueta "aprox. caución" o directamente dejar la caución fuera.

---

## 5. Precios de EE.UU. (subyacentes de CEDEARs)

| Fuente | Gratis | Historia | Ajustes | Términos | Estado |
|---|---|---|---|---|---|
| Yahoo Finance (chart v8) | Sí, no oficial | Décadas | `adjclose` + eventos split/div | ToS prohíben scraping y uso comercial | Funciona (verificado) |
| Stooq CSV (`/q/d/l/?s=aapl.us&i=d`) | — | — | — | — | **Hoy devuelve un desafío JavaScript anti-bot**; no usable desde backend (verificado) |
| Alpha Vantage | 25 req/día ([premium](https://www.alphavantage.co/premium/)) | 25+ años, pero `outputsize=full` y `DAILY_ADJUSTED` sólo premium ([docs](https://www.alphavantage.co/documentation/)) | Ajustado sólo en premium | Desde USD 49,99/mes | Estable |
| Tiingo | Starter: 500 símbolos/mes, 50 req/h, 1000 req/día, 1 GB ([pricing](https://www.tiingo.com/about/pricing)) | 30+ años | EOD con `adjClose` | **Licencia "internal use only"**: no se puede mostrar a terceros sin plan de redistribución | Estable |
| EODHD | 20 llamadas/día, 1 año de historia; EOD desde USD 19,99/mes ([pricing](https://eodhd.com/pricing)) | Según plan | Sí | Cobertura de BA no confirmada | Estable |
| Polygon / FMP | No revisado en detalle | — | — | — | — |

Para el DCA de un CEDEAR el subyacente en USD sólo hace falta si se elige el cálculo por "acciones equivalentes" (sección 1). Si se usa el precio en ARS del CEDEAR (data912) y el MEP, no hace falta.

---

## Recomendación para el MVP del simulador DCA

**Combinación mínima**:
- **Activo**: precio diario en ARS de data912 (`/historical/cedears|stocks/{ticker}`), con la ventana de BYMA Open Data como validación de los últimos 2 años.
- **Dólar**: MEP diario de argentinadatos (`/v1/cotizaciones/dolares/bolsa`, desde 2018-10), con el MEP implícito AL30/AL30D de data912 como fallback (desvío mediano 0,21%).
- **Inflación**: BCRA API v4.0 var. 27 (oficial, actualizada al último mes), con datos.gob.ar `148.3_INIVELNAL_DICI_M_26` como respaldo.
- **Plazo fijo**: BCRA var. 1190 (TNA personas humanas), simulando renovaciones a 30 días.

Con eso el simulador responde "si hubieras puesto $X por mes en Y desde 2020" en ARS nominales, ARS constantes y USD MEP, y lo compara contra plazo fijo y contra comprar dólar MEP. La caución puede entrar después con la var. 150 del BCRA como aproximación rotulada.

**Persistir todo localmente**. Un job de ingesta (o un comando manual en el MVP) baja las series a PostgreSQL con clave `(símbolo, fecha, fuente)` y la API de backtesting lee sólo de la base. Así los backtests son reproducibles aunque la fuente cambie o desaparezca, se respetan los rate limits (data912: 120 req/min) y no dependemos de la disponibilidad de terceros en cada request. Cada resultado guarda la fuente y la fecha de corte de los datos usados.

**Riesgos principales y mitigación simple**:
- *Licencias*: data912, argentinadatos, Ámbito y Yahoo no otorgan licencia de uso del dato, y los ToS de Yahoo prohíben el uso automatizado y comercial. BYMA prohíbe redistribuir. Para una demo o uso personal es aceptable. Antes de ofrecerlo públicamente, mostrar sólo resultados derivados (no las series crudas) y evaluar BYMA EOD (USD 30-50/mes) o IOL como fuente con contrato.
- *APIs no oficiales*: data912 se declara hobby y "I'll take it down". Mitigación: base local más un fallback por categoría (Yahoo `.BA` o Rava para precios, Ámbito para MEP) y un test de humo diario que avise si una fuente deja de responder.
- *Calidad y huecos*: hay ticks erróneos (AL30D 2021-11-04), bonos sólo desde 2021-09 en data912, MEP sólo desde 2018-10, argentinadatos rellena fines de semana y mezcla unidades en tasas (2024-08 → 2025-01). Mitigación: normalizar al calendario hábil de BYMA, filtrar saltos diarios > 40% salvo los que coincidan con un cambio de ratio conocido, y normalizar las tasas a fracción con una regla explícita (si valor > 1 → /100).
- *Cepo y brecha (2019-09 → 2025-04)*: nunca usar el A 3500 ni el oficial como dólar del inversor; usar MEP (o CCL para CEDEARs) y mostrar en la UI qué dólar se usó.
- *Cambio de base del IPC*: guardar variaciones mensuales y encadenarlas, sin depender de un índice con base fija. Rotular la serie oficial INDEC usada.
- *Ratios de CEDEAR*: Yahoo no ajusta por cambios de ratio (AAPL.BA cae a la mitad el 2024-01-24) y data912 parece ajustar sin documentarlo. Mantener una tabla manual `(ticker, fecha, ratio_anterior, ratio_nuevo)` armada a partir de los avisos de Comafi, y validar con ella cualquier serie de precios antes de usarla.

**Sin verificar**: endpoints, límites y términos de IOL y PPI; histórico y precio de la caución en BYMA; contenido de los XLSX de Comafi; términos de uso de datos.gob.ar, bluelytics, dolarapi y Rava; si data912 ajusta dividendos además de ratios; cobertura de `.BA` en EODHD y Alpha Vantage; detalle de Polygon y FMP.
