# WebApp CI/CD

API REST en ASP.NET Core 10 con SQLite y un listener TCP opcional en el puerto
6061. El proyecto usa xUnit para las pruebas automatizadas.

## Arquitectura

```text
push o pull_request a main
        |
        +--> pruebas xUnit + cobertura de líneas (mínimo 70%)
        +--> validación del build multi-arquitectura
                 |
                 +--> en push a main: publicar latest y el SHA en Docker Hub
                              |
                              +--> SSH a EC2, reemplazar el contenedor y comprobar HTTP
```

La API HTTP se publica en el puerto 80 del contenedor. El socket TCP escucha
en 6061. El despliegue expone HTTP en el puerto 80 y TCP en 6061. SQLite y los
backups se guardan en `/opt/webapp` en EC2 para sobrevivir al reemplazo del
contenedor.

**Este workflow usa stop/start y puede causar una interrupción breve.** No es
un despliegue sin tiempo de inactividad; para eso se necesitaría una estrategia
blue/green con proxy o balanceador.

## Requisitos

- .NET SDK 10.
- Docker.
- Repositorio Docker Hub `twistabledoor73/webapp`.
- Instancia Ubuntu EC2 con Docker y `curl` instalados.
- Reglas de entrada en el Security Group:
  - TCP 22 desde un origen administrativo autorizado.
  - TCP 80 para la API HTTP.
  - TCP 6061 desde los clientes autorizados que necesiten el socket.

No abras SSH a todo Internet. Los runners hospedados por GitHub no tienen una
IP de salida fija en la configuración estándar; limita el acceso mediante un
runner con salida estática o el mecanismo aprobado para el curso.

## Pruebas y cobertura local

```bash
dotnet test WebApp.slnx --configuration Release \
  --collect:"XPlat Code Coverage" \
  --settings coverlet.runsettings
```

La configuración excluye `Program.cs` (arranque de la aplicación) y código
generado bajo `obj/`; el umbral del workflow se calcula sobre el código fuente
de la aplicación. La ejecución local verificada alcanzó 94.77% de cobertura de
líneas. El pipeline imprime el porcentaje y falla si es menor que 70%.

## Docker local

```bash
docker build -t webapp:local .
docker run -d --name webapp-local \
  -p 8080:80 -p 6061:6061 \
  webapp:local
```

Prueba HTTP:

```bash
curl -i http://localhost:8080/api/Categorias
```

Prueba TCP:

```bash
printf '%s\n' '{"get":1}' | nc -w 3 127.0.0.1 6061
```

El contenedor local sin un volumen pierde su SQLite al eliminarse. Para
conservar datos localmente, añade un volumen dedicado al archivo de base de
datos y a `backups`.

## Configuración de GitHub Actions

En **Settings → Secrets and variables → Actions**, crea estos secrets:

| Secret | Valor |
|---|---|
| `DOCKERHUB_USERNAME` | Usuario de Docker Hub |
| `DOCKERHUB_TOKEN` | Personal Access Token de Docker Hub con permiso de escritura |
| `EC2_HOST` | IP pública o DNS de la instancia |
| `EC2_USER` | Normalmente `ubuntu` |
| `EC2_SSH_KEY` | Contenido privado de la clave PEM asociada a EC2 |

No guardes la clave PEM, el PAT, una contraseña ni la IP de EC2 en el
repositorio. El repositorio de Docker Hub debe ser público para que EC2 pueda
descargar la imagen sin almacenar otro token en el servidor.

El usuario SSH de EC2 debe poder ejecutar Docker mediante `sudo` sin prompt
interactivo. El host necesita también `curl` para la comprobación de salud.

## Flujo automático

- `push` y `pull_request` a `main`: ejecutan pruebas, cobertura y build Docker
  para `linux/amd64` y `linux/arm64`.
- Solo `push` a `main`: inicia sesión en Docker Hub con el PAT y publica
  `twistabledoor73/webapp:latest` y `twistabledoor73/webapp:<commit-sha>`.
- Tras publicar: conecta a EC2 por SSH, descarga el tag del commit, conserva
  `database.db` y los backups, reemplaza el contenedor, publica los puertos
  80/6061 y verifica `GET /api/Categorias`. Si la verificación falla, intenta
  restaurar la imagen anterior y marca el job como fallido.

Para validar el flujo, crea una rama, abre un pull request hacia `main` y
confirma que pasan tests y build. Después de configurar todos los secrets,
fusiona el PR o haz un `push` a `main` para iniciar publicación y despliegue.
