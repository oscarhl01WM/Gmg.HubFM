import { spawnSync } from "node:child_process";
import { chmodSync, existsSync, mkdirSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const projectRoot = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const certificateConfig = `[req]
distinguished_name = subject
x509_extensions = extensions
prompt = no
[subject]
CN = localhost
[extensions]
subjectAltName = @names
[names]
DNS.1 = localhost
IP.1 = 127.0.0.1
IP.2 = ::1
`;

// Certificado autocontenido: no instala una CA ni modifica el llavero del sistema.
export function ensureLocalCertificate(certificateDir, run = spawnSync) {
  const key = join(certificateDir, "localhost-key.pem");
  const cert = join(certificateDir, "localhost.pem");
  const config = join(certificateDir, "openssl.cnf");
  mkdirSync(certificateDir, { recursive: true, mode: 0o700 });

  if (existsSync(key) && existsSync(cert)) {
    const check = run("openssl", ["x509", "-checkend", "86400", "-noout", "-in", cert], {
      stdio: "ignore",
    });
    if (!check.error && check.status === 0) return { key, cert };
  }

  writeFileSync(config, certificateConfig, { mode: 0o600 });
  const result = run(
    "openssl",
    [
      "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-sha256", "-days", "365",
      "-keyout", key, "-out", cert, "-config", config, "-extensions", "extensions",
    ],
    { stdio: "ignore" },
  );
  if (result.error || result.status !== 0 || !existsSync(key) || !existsSync(cert)) {
    throw new Error("No se pudo generar el certificado local. Comprueba que OpenSSL esté instalado.");
  }
  chmodSync(key, 0o600);
  return { key, cert };
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    const { key, cert } = ensureLocalCertificate(join(projectRoot, "certificates", "local"));
    console.log("HTTPS local con certificado autofirmado; el navegador puede solicitar confirmación.");
    const result = spawnSync(
      process.execPath,
      [join(projectRoot, "node_modules", "next", "dist", "bin", "next"), "dev", "--experimental-https",
        "--experimental-https-key", key, "--experimental-https-cert", cert, ...process.argv.slice(2)],
      { cwd: projectRoot, stdio: "inherit" },
    );
    if (result.error) throw result.error;
    process.exitCode = result.status ?? 1;
  } catch (error) {
    console.error(error instanceof Error ? error.message : "No se pudo iniciar HTTPS local.");
    process.exitCode = 1;
  }
}
