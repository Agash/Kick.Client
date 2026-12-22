// Kick describes a response as allOf [the general envelope, the typed "data"]. The envelope declares an untyped "data"
// itself, and Kiota keeps that one, so the typed data would be missing from the generated client. This merges each
// such allOf into one object, in which the typed "data" wins.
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

flatten(contract.paths);
if (merged === 0) {
  throw new Error("No response envelope found: the contract changed, check whether this step is still needed.");
}

writeFileSync(file, `${JSON.stringify(contract, null, 2)}\n`);
console.log(`Merged ${merged} response envelopes.`);
