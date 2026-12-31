// Kick describes a response as allOf [the general envelope, the typed "data"]. The envelope declares an untyped "data"
// itself, and Kiota keeps that one, so the typed data would be missing from the generated client. This merges each
// such allOf into one object, in which the typed "data" wins.
//
// Error answers declare "data" and "pagination" without a type and never fill them; they are left out.
//
// The query parameters declare ids as int64, the bodies give the same ids no format or uint64. All of them become int64.
//
// The OAuth endpoints are on another server; KickOAuthClient has them.
//
// The Drops API is documented at https://docs.kick.com but missing from the contract. openapi/kick-drops.json has it.
import { readFileSync, writeFileSync } from "node:fs";

const file = process.argv[2];
const contract = JSON.parse(readFileSync(file, "utf8"));
let merged = 0;

const resolve = (schema) =>
  schema.$ref ? schema.$ref.split("/").slice(1).reduce((node, key) => node[key], contract) : schema;

function flatten(node) {
  if (node === null || typeof node !== "object") {
    return;
  }

  if (Array.isArray(node.allOf) && node.allOf.some((part) => part.$ref === "#/components/schemas/httpx.Response")) {
    const parts = node.allOf.map(resolve);
    delete node.allOf;
    node.type = "object";
    node.properties = Object.assign({}, ...parts.map((part) => part.properties));
    merged++;
  }

  Object.values(node).forEach(flatten);
}

const drops = JSON.parse(readFileSync(new URL("../openapi/kick-drops.json", import.meta.url), "utf8"));
for (const path of Object.keys(drops.paths)) {
  if (path in contract.paths) {
    throw new Error(`The contract declares ${path} now: remove it from openapi/kick-drops.json.`);
  }
}

for (const path of Object.keys(contract.paths).filter((path) => path.startsWith("/oauth/"))) {
  delete contract.paths[path];
}

Object.assign(contract.paths, drops.paths);
Object.assign(contract.components.schemas, drops.schemas);

flatten(contract.paths);
for (const { properties = {} } of Object.values(contract.components.schemas)) {
  for (const name of ["data", "pagination"]) {
    if (properties[name] && Object.keys(properties[name]).length === 0) {
      delete properties[name];
    }
  }
}

function widenIds(node) {
  if (node === null || typeof node !== "object") {
    return;
  }

  for (const [name, property] of Object.entries(node.properties ?? {})) {
    if (property.type === "integer" && (name === "id" || name.endsWith("_id"))) {
      property.format = "int64";
    }
  }

  Object.values(node).forEach(widenIds);
}

widenIds(contract);

if (merged === 0) {
  throw new Error("No response envelope found: the contract changed, check whether this step is still needed.");
}

writeFileSync(file, `${JSON.stringify(contract, null, 2)}\n`);
console.log(`Merged ${merged} response envelopes.`);
