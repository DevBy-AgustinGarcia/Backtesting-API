# Guía para el agente: evolución de Backtesting-API

> Documento de contexto para Claude Code. Leelo completo antes de proponer nada.
> Tu rol en esta etapa es **ayudar a diseñar**, no a codear a ciegas: hacé preguntas,
> cuestioná supuestos y bajá las ideas a un PRD y a issues concretos.

## Quién soy y qué busco

Soy Agustín García (GitHub: `DevBy-AgustinGarcia`). Este repo empezó como side project
y quiero que tenga potencial de convertirse en un producto real. También estoy usando
este proyecto para **aprender el flujo de trabajo de las skills de Matt Pocock**, así que
explicame brevemente qué hace cada skill cuando la usemos y por qué es el paso correcto.

## Estado actual del repo

Stack: .NET 10, clean architecture en capas.

- `PortfolioAnalytics.Domain`: entidades (Portfolio, Position, BacktestRun, MarketDataPoint,
  PerformanceMetrics, StrategyDefinition), value object `Money`, servicio `BacktestCalculator`.
- `PortfolioAnalytics.Application`: handlers por caso de uso (RunBacktest, CreatePortfolio,
  AddPosition, SyncMarketData, Login/Register, etc.) y DTOs.
- `PortfolioAnalytics.Infrastructure`: JWT, BCrypt, repositorios **in-memory**.
- `PortfolioAnalytics.Api`: controllers.
- `tests`: unit (incluye cola y worker de backtests) e integration.

### Limitaciones conocidas (revisión inicial)

1. **Una sola estrategia implementada.** `BacktestCalculator` solo hace buy-and-hold.
   El enum `StrategyType` ya declara `SmaCrossover`, `Rebalance` y `Custom` sin implementación.
2. **Sin datos reales.** Todo es in-memory; `Infrastructure/ExternalServices` está vacío.
   No hay persistencia (carpetas de EF Core / Dapper vacías).
3. **Métricas a pulir:**
   - El Sharpe no descuenta tasa libre de riesgo.
   - `initialCash` no genera una curva de equity (solo métricas porcentuales).
   - El conteo de trades es siempre 0 o 1.
   - La anualización se rompe con rangos de fechas muy cortos.
   - La volatilidad usa varianza poblacional (evaluar si conviene muestral).
4. El motor no modela comisiones, slippage ni posiciones múltiples.

Repo relacionado: `Basic-EMAvsDCA_Strategy_engine` (Python) tiene lógica de EMA vs DCA que
puede servir como referencia de estrategias.

## Visión de producto

**Backtesting pensado para el inversor argentino.** Las herramientas existentes asumen
un inversor en dólares en mercado estadounidense. El diferencial:

- Resultados en **pesos ajustados por inflación** (CPI / INDEC) y en **dólar MEP / CCL**.
- Activos locales: **CEDEARs**, bonos, acciones del Merval.
- Benchmarks locales: **plazo fijo, caución, dólar**. La pregunta clave del usuario es
  "¿esta estrategia le ganó al plazo fijo? ¿y al dólar?".
- Usuario objetivo: inversor minorista que hoy hace estas cuentas a mano en Excel.

### Ideas de producto derivadas

- **Simulador de DCA simple** ("si hubieras puesto $X por mes en Y desde 2020…"):
  puerta de entrada viral y compartible hacia el motor completo.
- A futuro: comparador de estrategias, alertas, API pública para terceros.

## Roadmap tentativo (a validar en el diseño)

1. **Motor:** SMA crossover, curva de equity, conteo real de trades, Sharpe con tasa libre
   de riesgo, comisiones básicas.
2. **Datos:** integrar una fuente de precios real detrás de `IMarketDataRepository` y
   persistencia real.
3. **Capa argentina:** series de inflación y tipo de cambio, conversión de resultados,
   benchmarks locales.
4. **Producto:** simulador DCA como primer feature visible para usuarios.

## Preguntas abiertas para cuestionarme

- ¿De dónde salen los datos de CEDEARs, MEP/CCL e inflación? ¿Costo, licencia, frecuencia?
- ¿Cómo convierto correctamente una serie en USD a pesos reales (qué tipo de cambio, qué
  fecha de ajuste)?
- ¿El primer usuario es una persona en una web o un dev consumiendo la API?
- ¿Conviene un modelo de estrategias como plugins (`Custom`) o empezar con un set cerrado?
- ¿Qué es lo mínimo que alguien usaría y recomendaría?

## Cómo quiero trabajar (flujo con skills de Matt Pocock)

Verificá los nombres exactos de las skills instaladas, pueden variar según la versión.

1. `/setup-matt-pocock-skills` una vez en el repo (issue tracker, dónde guardar docs).
2. **Grilling** (`/grill-me` o `/grill-with-docs`): interrogame sobre la visión y las
   preguntas abiertas hasta que el diseño esté claro. Usá este documento como punto de partida.
3. **Modelado de dominio**: revisar entidades actuales y definir las nuevas (estrategia,
   trade, curva de equity, serie de inflación, tipo de cambio).
4. `/to-prd`: escribir el PRD del primer hito.
5. `/to-issues`: partir el PRD en issues chicos e independientes.
6. `/tdd`: implementar issue por issue con tests primero.
7. Code review antes de cada merge. Las decisiones importantes van a `docs/adr/`.

## Reglas

- No rompas la separación de capas: el dominio no conoce HTTP ni infraestructura.
- Los cálculos financieros siempre con tests que tengan valores esperados verificables a mano.
- Usá `decimal` para dinero; si convertís a `double` para `Math.Pow`/`Sqrt`, que sea explícito.
- Antes de agregar dependencias externas, preguntame.
- Hablame en español.
