# Testing Environment Specification

## Purpose

Define cómo Chunker se ejecuta en modo verificación de forma aislada: una base de datos descartable y un puerto propios, con la garantía por código de que una verificación nunca lee ni escribe la base real ni la de desarrollo.

## Requirements

### Requirement: Entorno de verificación aislado

El sistema DEBE, cuando se ejecuta en el entorno `Testing`, usar una base de datos **descartable** separada de la base real y de la de desarrollo, y escuchar en un **puerto distinto** del de producción/servicio. La configuración DEBE estar fijada en el entorno (no depender de que quien verifica recuerde variables de entorno).

#### Scenario: Arranque en modo verificación usa la base descartable

- **WHEN** el backend arranca con el entorno `Testing`
- **THEN** usa la base de datos descartable configurada para ese entorno (nunca la real) y escucha en el puerto alterno

#### Scenario: La base descartable se puede recrear sin afectar otras

- **WHEN** se borra el archivo de la base descartable y se vuelve a arrancar en `Testing`
- **THEN** las migraciones la recrean vacía al iniciar, sin tocar la base real ni la de desarrollo

### Requirement: Negativa a verificar contra la base real o de desarrollo

El sistema DEBE negarse a iniciar en el entorno `Testing` si la cadena de conexión resuelve a la base de producción (la ruta real) o a la de desarrollo, deteniéndose con un mensaje de error claro en vez de arrancar. En cualquier otro entorno este guard NO aplica.

#### Scenario: Cadena apuntando a la base real aborta el arranque

- **WHEN** el backend arranca en `Testing` y su cadena de conexión resuelve a la base real o a la de desarrollo
- **THEN** el proceso no arranca y reporta un error explicando que en verificación no se permite la base real

#### Scenario: Cadena apuntando a la base descartable arranca bien

- **WHEN** el backend arranca en `Testing` y su cadena de conexión resuelve a la base descartable
- **THEN** el backend inicia normalmente

### Requirement: Producción y desarrollo no se alteran

El sistema DEBE mantener intacto el comportamiento de los entornos `Development` y `Production`: la base descartable, el puerto alterno y el guard aplican **solo** al entorno `Testing`.

#### Scenario: Producción sigue usando la base real

- **WHEN** el backend arranca en `Production`
- **THEN** usa la base real configurada y el guard de verificación no interviene

#### Scenario: Desarrollo sigue usando su base de desarrollo

- **WHEN** el backend arranca en `Development`
- **THEN** usa su base de desarrollo habitual y el guard de verificación no interviene
