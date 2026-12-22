import assert from "node:assert/strict";
import { mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { afterEach, test } from "node:test";
import { ensureLocalCertificate } from "./dev-https.mjs";

const directories = [];
function temporaryDirectory() {
  const directory = mkdtempSync(join(tmpdir(), "hub-dev-https-"));
  directories.push(directory);
  return directory;
}
afterEach(() => {
  for (const directory of directories.splice(0)) rmSync(directory, { recursive: true, force: true });
});

test("genera un certificado local sin instalar una autoridad", () => {
  const directory = temporaryDirectory();
  const commands = [];
  const result = ensureLocalCertificate(directory, (command, args) => {
    commands.push([command, ...args]);
    writeFileSync(join(directory, "localhost-key.pem"), "clave de prueba");
    writeFileSync(join(directory, "localhost.pem"), "certificado de prueba");
    return { status: 0 };
  });
  assert.equal(result.cert, join(directory, "localhost.pem"));
  assert.equal(commands.length, 1);
  assert.deepEqual(commands[0].slice(0, 3), ["openssl", "req", "-x509"]);
  assert.ok(!commands[0].includes("-install"));
});

test("reutiliza el certificado vigente y regenera uno vencido", () => {
  const directory = temporaryDirectory();
  writeFileSync(join(directory, "localhost-key.pem"), "clave de prueba");
  writeFileSync(join(directory, "localhost.pem"), "certificado de prueba");
  const calls = [];
  ensureLocalCertificate(directory, (command, args) => {
    calls.push(args[0]);
    return { status: 0 };
  });
  assert.deepEqual(calls, ["x509"]);

  calls.length = 0;
  ensureLocalCertificate(directory, (command, args) => {
    calls.push(args[0]);
    return { status: args[0] === "x509" ? 1 : 0 };
  });
  assert.deepEqual(calls, ["x509", "req"]);
});

test("informa un error si OpenSSL no está disponible", () => {
  assert.throws(
    () => ensureLocalCertificate(temporaryDirectory(), () => ({ error: new Error("missing") })),
    /Comprueba que OpenSSL esté instalado/,
  );
});
