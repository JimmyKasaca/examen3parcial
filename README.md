# Nomina UNICAH

Sistema de nómina en ASP.NET Core MVC con Entity Framework Core y SQLite. Es el proyecto base del examen final de Programación de Negocios.

## Requisitos

- SDK de .NET 10 (el mismo del ERP de clase). Compruebe con `dotnet --version`.
- Git y un navegador.

## Cómo ejecutarlo

```
git clone https://github.com/ludwin22/examen3parcial.git
cd examen3parcial
dotnet run
```

Abra http://localhost:5080. La primera ejecución crea `nomina.db` y carga los datos del examen; puede tardar unos segundos.

## Usuarios de prueba

Todos usan la contraseña `Examen.Nomina2026`. Son cuentas locales de práctica.

| Correo | Rol | Qué puede hacer |
|---|---|---|
| admin@nomina.test | Administrador | Todo |
| planillero@nomina.test | Planillero | Registrar horas extra, ausencias y ajustes; generar y recalcular planillas |
| consulta@nomina.test | Consulta | Solo ver |

## Escenarios del examen

En *Inicio*, con el usuario administrador, elija un **escenario (1 a 8)** y presione **Cargar escenario**. Cada escenario tiene sus propios salarios, horas extra, préstamos y ajustes, y deja empleados, ausencias, parámetros y planillas en su estado inicial. La tarjeta *Escenario cargado* indica cuál está activo. Cargar un escenario no cambia el código.

Cada pregunta del examen indica qué escenario cargar. Cárguelo antes de empezar la pregunta; si no, los resultados de una pregunta alteran la siguiente.

Al reiniciar la aplicación los datos se conservan. Si una pregunta le pide modificar código, cargue primero el escenario, haga el cambio, reinicie la aplicación sin volver a cargar el escenario y, al terminar, descarte el cambio con `git restore .`.

## Qué hace el sistema

- **Empleados**: salario mensual, departamento, fecha de ingreso y fecha de baja.
- **Horas extra**: por fecha, cantidad y tipo (diurna, mixta, nocturna). Solo se pagan las aprobadas.
- **Ausencias**: con o sin goce de salario.
- **Préstamos**: cuota mensual que se descuenta en planilla; el saldo baja cuando la planilla se paga.
- **Ajustes**: correcciones que se aplican en la planilla de un periodo (positivo suma, negativo descuenta).
- **Planillas**: se generan por mes en estado Borrador; luego se aprueban y se pagan. También pueden anularse antes de pagarse.
- **Reporte**: totales de un periodo por departamento.
- **Parámetros**: techo y tasas del IHSS, tasa del RAP, recargos de horas extra y tabla del ISR.

## Reglas generales del cálculo

- El mes se trabaja como mes comercial de 30 días; el salario se paga en proporción a los días trabajados.
- La hora ordinaria se obtiene del salario mensual entre 240 horas; cada tipo de hora extra tiene su recargo.
- El IHSS se calcula sobre el total de ingresos hasta el techo de cotización; el RAP, sobre lo que excede ese techo.
- El ISR se proyecta a un año con el salario mensual, se le resta la deducción por gastos médicos y se aplica la tabla progresiva.
- Neto = total de ingresos − total de deducciones.

El detalle exacto (redondeos, orden de las operaciones, casos límite) está en el código. Los parámetros cargados son los de este ejercicio: para el examen cuentan los valores y las reglas de este sistema, no los de otra fuente.

## Estructura

```
Controllers/   Reciben las peticiones y devuelven vistas o redirecciones
Models/        Entidades y modelos de vista
Views/         Pantallas Razor
Services/      Reglas de negocio (cálculo, planillas, reporte)
Datos/         Contexto de EF Core, carga inicial y semilla.json
wwwroot/       Hoja de estilos
```
