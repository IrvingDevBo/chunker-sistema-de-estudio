# Spec Delta

## MODIFIED Requirements

### Requirement: Autoreporte a las 3 fallas

Una tarjeta con 3 o más fallas, contadas desde su última edición (o desde su creación si nunca se editó), SHALL aparecer en el panel de tarjetas reportadas con el motivo "falló 3 veces". Cuentan como falla un "fallé" en la práctica y un "Otra vez" en el repaso espaciado, sumados en un solo contador. Al editarla, el conteo vuelve a cero y sale del panel si no tiene otro reporte abierto.

#### Scenario: Tercera falla

- **WHEN** una tarjeta acumula su tercer "fallé" desde su última edición
- **THEN** aparece en el panel de reportadas con el motivo "falló 3 veces"

#### Scenario: Fallas anteriores a la edición no cuentan

- **WHEN** una tarjeta falló 3 veces, se editó, y después falló 1 vez
- **THEN** no aparece en el panel por fallas

#### Scenario: "Otra vez" del repaso suma al conteo

- **WHEN** una tarjeta aprobada, sin ediciones posteriores, recibe "Otra vez" dos veces en el repaso y un "fallé" en una práctica
- **THEN** aparece en el panel de reportadas con el motivo "falló 3 veces"

#### Scenario: Una calificación deshecha no cuenta

- **WHEN** el usuario califica "Otra vez" y la deshace dentro del plazo
- **THEN** esa calificación no suma al conteo de fallas

## ADDED Requirements

### Requirement: La marca "revisar" entra al panel de reportadas

Una tarjeta con la marca "revisar" abierta SHALL aparecer en el panel de tarjetas reportadas, sin esperar fallas. Cada fila del panel SHALL indicar el origen de cada reporte abierto (marca en la práctica, marca "revisar" o 3 fallas). Una tarjeta con varios reportes aparece una sola vez y muestra todos sus orígenes. Editar la tarjeta la saca del panel.

#### Scenario: Marcar "revisar" en el repaso

- **WHEN** el usuario marca "revisar" una tarjeta durante el repaso
- **THEN** la tarjeta aparece en el panel de reportadas con el origen "revisar"

#### Scenario: Varios orígenes en una fila

- **WHEN** una tarjeta tiene la marca "revisar" abierta y además 3 fallas desde su última edición
- **THEN** aparece una sola vez en el panel, con los dos orígenes

#### Scenario: Editar cierra todos los orígenes

- **WHEN** se edita una tarjeta que estaba en el panel por la marca "revisar"
- **THEN** sale del panel

### Requirement: El prompt de evaluación de la ronda sigue el protocolo de tutor

El texto que se exporta para evaluar una ronda SHALL seguir el protocolo de tutor: la IA explica los errores y verifica las respuestas que escribe el usuario, sin escribir las respuestas por él. Si sugiere preguntas nuevas, SHALL entregar solo la pregunta para que el usuario escriba la respuesta. Cuando no esté segura de algo, SHALL decirlo en lugar de afirmarlo.

#### Scenario: Sin respuestas escritas por la IA

- **WHEN** el usuario exporta una ronda para evaluarla
- **THEN** el prompt pide explicar los errores y verificar las respuestas que el usuario reescribe
- **AND** no pide a la IA redactar versiones corregidas de las respuestas

#### Scenario: Preguntas nuevas sin respuesta

- **WHEN** el prompt de la ronda pide sugerir preguntas nuevas
- **THEN** pide entregar solo el texto de la pregunta, para que el usuario escriba la respuesta

#### Scenario: Declarar la incertidumbre

- **WHEN** el usuario lee el prompt exportado
- **THEN** el prompt pide a la IA decir cuándo no está segura de que una respuesta sea correcta

### Requirement: Guía después de copiar para la IA

Después de copiar cualquier "Revisar con IA", la misma pantalla SHALL mostrar la confirmación "Copiado", los pasos a seguir (pegar en Claude, estudiar y escribir las respuestas, copiar el bloque final, pegarlo aquí), el área para pegar el resultado y un desplegable, cerrado por defecto, con el texto exacto que se copió.

#### Scenario: Pasos y área de pegado tras copiar

- **WHEN** el usuario pulsa "Revisar con IA" y la copia funciona
- **THEN** ve "Copiado", los pasos a seguir y el área para pegar el resultado, sin cambiar de pantalla

#### Scenario: Ver lo que se copió

- **WHEN** el usuario abre el desplegable "Ver lo que se copió"
- **THEN** ve el texto exacto que está en el portapapeles

#### Scenario: El desplegable empieza cerrado

- **WHEN** aparece la guía tras copiar
- **THEN** el texto copiado está oculto hasta que el usuario abre el desplegable
