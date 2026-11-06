## MODIFIED Requirements

### Requirement: Practicar de nuevo tras actualizar

Al cerrar una práctica, la UI SHALL ofrecer "Practicar de nuevo" como acción del cierre, haya importado mejoras o no. Arma una ronda nueva con TODAS las tarjetas de esa práctica, barajadas, con las mejoradas (si las hay) entre las demás, y avisa "mejor tras un descanso o mañana". El aviso no bloquea.

#### Scenario: Ronda nueva con todas las tarjetas

- **WHEN** una práctica de 10 tarjetas tuvo 3 mejoradas y el usuario pulsa "Practicar de nuevo"
- **THEN** se crea una ronda con las 10 tarjetas en orden barajado
- **AND** se muestra el aviso "mejor tras un descanso o mañana"

#### Scenario: Tarjeta borrada desde entonces

- **WHEN** una de las tarjetas de la práctica original fue borrada
- **THEN** la ronda nueva incluye solo las que siguen existiendo

#### Scenario: Cierre sin revisar con IA

- **WHEN** el usuario cierra una práctica y no importa ninguna mejora
- **THEN** el cierre ya ofrece "Practicar de nuevo"
