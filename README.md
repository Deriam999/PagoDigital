# PagoDigital

Sistema web de pago digital con código de verificación. **Todo el dinero es ficticio:** las recargas se simulan dentro del propio sistema, sin servicios de pago externos y sin tarjetas.

Proyecto del curso **ISB-16 Programación III** — Universidad Internacional San Isidro Labrador (UISIL), Ingeniería en Sistemas. Docente: Jonathan Guido Campos.

## Integrantes

Deriam Góngora Moreno

## Descripción

Hay dos roles:

- **Cliente:** recarga saldo ficticio y paga cobros ingresando un código de 6 dígitos.
- **Conductor:** crea cobros (monto y descripción), recibe el código de 6 dígitos con vigencia de 5 minutos, valida los pagos recibidos y consulta reportes.

Flujo: el Conductor crea un cobro el sistema genera el código el Cliente lo ingresa y ve el detalle confirma el sistema valida vigencia, uso único y fondos y, en una sola transacción, descuenta al Cliente y acredita al Conductor el Conductor valida el pago.

## Tecnologías

- C# con **ASP.NET Core MVC** (.NET 10) y vistas **Razor**
- **Entity Framework Core 10** con migraciones y **SQL Server**
- **ASP.NET Core Identity**
- Bootstrap 5 y jQuery Validation

## Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server 
- Visual Studio y Git

## Usuarios de prueba

Registrarlos desde la pantalla **Registrarse** de la aplicación:

 Cliente: cliente@prueba.com: Prueba123
 Conductor: conductor@prueba.com: Prueba123

## Demostración del flujo

1. Iniciar sesión como **Cliente** y recargar saldo (de $1 a $500).
2. En otra ventana de incognito, iniciar sesión como **Conductor** y crear un cobro: se muestra el código de 6 dígitos.
3. El **Cliente** entra a *Pagar*, escribe el código, revisa el detalle y confirma.
4. El **Conductor** ve el cobro como *Pagado* y lo marca como *Validado*.
5. El **Conductor** consulta los reportes y exporta el detalle de pagos a CSV.

## Reglas del sistema

- Recargas: de $1 a $500, con máximo 2 decimales.
- Cobros: de $0.01 a $10,000. El código de 6 dígitos vence a los 5 minutos y solo puede pagarse una vez.
- Tras 5 códigos incorrectos seguidos, el Cliente queda bloqueado 5 minutos.
- Tras 5 intentos de inicio de sesión fallidos, la cuenta se bloquea 5 minutos.


## Seguridad

- Contraseñas con hash y sal (ASP.NET Core Identity); política mínima y bloqueo por intentos fallidos.
- Control de acceso por rol con `[Authorize(Roles = ...)]` y verificación de que cada registro pertenece al usuario autenticado.
- Token antifalsificación (`[ValidateAntiForgeryToken]`) en todos los formularios que cambian datos.
- El saldo solo se modifica en el servidor; el monto de un pago sale de la base de datos, nunca del navegador.
- Pago en una transacción con control de concurrencia optimista (`rowversion`) e índice único contra el doble pago.
- Códigos generados con un generador aleatorio criptográficamente seguro.
- Exportación a CSV protegida contra inyección de fórmulas.
- Secretos fuera del repositorio (User Secrets).