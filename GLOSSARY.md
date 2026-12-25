# Portfolio Analytics

Backtesting y simulación de inversiones pensados para el inversor minorista argentino, con resultados expresados en pesos constantes y en dólares.

## Simulación

**Simulación DCA**:
Cálculo de cuánto valdría hoy haber invertido un monto fijo en un activo con una frecuencia regular durante un período pasado.
_Avoid_: Backtest DCA, simulador

**Aporte**:
Cada compra periódica de una Simulación DCA, por el monto definido por el usuario.
_Avoid_: Compra, depósito, cuota

**Moneda del aporte**:
Unidad en la que el usuario fija el monto del Aporte: Pesos constantes o Dólar MEP.

**Benchmark**:
Alternativa de inversión contra la que se compara una Simulación DCA, aplicando los mismos Aportes en las mismas fechas.
_Avoid_: Referencia, comparativa

**Calendario de aportes**:
Las fechas en que ocurren los Aportes, definidas por un período (semanal, mensual o trimestral) y un día dentro de ese período.
_Avoid_: Frecuencia, schedule

**TIR anual**:
Tasa anual que iguala los Aportes con el valor final; es la métrica para comparar una Simulación DCA contra sus Benchmarks.
_Avoid_: Rendimiento, retorno anualizado, XIRR

**Curva de valor**:
Valor de la tenencia en cada fecha de Aporte y en la fecha final de la simulación.
_Avoid_: Curva de equity, evolución

**Comisión**:
Porcentaje que se descuenta de cada Aporte al comprar el activo; no se aplica a los Benchmarks.

## Monedas

**Pesos constantes**:
Pesos ajustados por inflación (IPC INDEC) para expresar montos de distintas fechas en el poder de compra de una misma fecha.
_Avoid_: Pesos reales, pesos ajustados

**Dólar MEP**:
Tipo de cambio que obtiene el inversor minorista comprando un bono en pesos y vendiéndolo en dólares en el mercado local.
_Avoid_: Dólar bolsa, dólar oficial

**Dólar CCL**:
Tipo de cambio implícito al comprar un activo en pesos en el mercado local y venderlo en dólares en el exterior; es el que define el precio en pesos de un activo de EE.UU. comprado vía CEDEAR.
_Avoid_: Contado con liqui, dólar cable
