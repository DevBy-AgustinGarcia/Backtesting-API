# Datos de mercado ingeridos a PostgreSQL desde fuentes gratuitas no oficiales

Para el MVP, las series de precios, dólar MEP, inflación y tasas se descargan de fuentes gratuitas sin licencia formal (data912, argentinadatos) y oficiales (BCRA) mediante una ingesta que las guarda en PostgreSQL con clave (símbolo, fecha, fuente). Las simulaciones leen sólo de la base, nunca de la fuente en el request. Así los resultados son reproducibles, se respetan los rate limits y el producto sigue funcionando si una fuente no oficial cae. Como esas fuentes no otorgan licencia de redistribución, la API expone sólo resultados derivados, nunca las series crudas.

Los precios de EE.UU. salen de Yahoo Finance, cuyos términos prohíben el uso automatizado y comercial. No se evaden bloqueos (rotación de IPs, user-agents falsos): la ingesta pide pocas series una vez por día y todo queda cacheado en la base, que es lo que evita que nos bloqueen.

## Consecuencias

- Antes de abrir el producto al público hay que reevaluar una fuente con contrato (BYMA EOD, USD 30-50/mes, o IOL).
- Detalle de fuentes y riesgos en `docs/research/fuentes-datos-ar.md`.
