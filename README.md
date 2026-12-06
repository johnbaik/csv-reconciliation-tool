# CSV Reconciliation Tool

A .NET 10 console tool that compares the CSV files of two folders and reports which rows are in both,
which are only in the first folder and which are only in the second. File pairs are processed in parallel.

## Build and test

Requires the .NET 10 SDK.

```bash
dotnet build
dotnet test
```

## Run

```bash
dotnet run --project src/CsvReconciliation.Cli -- \
  --FolderA samples/invoices/FolderA \
  --FolderB samples/invoices/FolderB \
  --RulesPath samples/rules-invoice.json \
  --OutputFolder output
```

Matching on two fields, comparing every file with every file:

```bash
dotnet run --project src/CsvReconciliation.Cli -- \
  --FolderA samples/customers/FolderA \
  --FolderB samples/customers/FolderB \
  --RulesPath samples/rules-name.json \
  --OutputFolder output \
  --PairingMode AllAgainstAll
```

## Settings

Every setting can be passed on the command line (`--Name value`) or as an environment variable with the same name.

| Setting | Default | Description |
|---|---|---|
| `FolderA` | required | First folder of CSV files |
| `FolderB` | required | Second folder of CSV files |
| `RulesPath` | required | JSON file with the matching rule |
| `OutputFolder` | `output` | Where the results are written |
| `PairingMode` | `ByFileName` | `ByFileName`: compare files with the same name. `AllAgainstAll`: compare every file of A with every file of B |
| `DegreeOfParallelism` | CPU cores | How many file pairs run at the same time |
| `Delimiter` | `,` | Column delimiter, e.g. `;` |
| `HasHeader` | `true` | `false` if the files have no header row; columns are then named `Column1`, `Column2`, ... |
| `LargeFileThresholdMb` | `100` | A pair with a file larger than this is split into parts |
| `WorkerCount` | `4` | Number of parts a large pair is split into, and how many of them run at the same time |

Invalid settings stop the tool with exit code `1` and one line per problem, e.g.
`Invalid setting: FolderA 'x' does not exist.`

## Matching rule

```json
{ "matchingFields": ["InvoiceId"], "caseSensitive": false, "trim": true }
```

```json
{ "matchingFields": ["FirstName", "LastName"], "caseSensitive": false, "trim": true }
```

| Field | Default | Description |
|---|---|---|
| `matchingFields` | | One field, or two fields that must both match |
| `caseSensitive` | `false` | `false`: `abc` matches `ABC` |
| `trim` | `false` | `true`: spaces around a value are ignored |

Two rows match when their matching fields are equal. The other columns are not compared, and all values are written
to the output exactly as they are in the input.

## Output

```
output/
  global-summary.json        totals, the result of each pair, missing files
  January/                   one folder per pair (AllAgainstAll: e.g. Athens-Berlin/)
    matched.csv              rows found in both files, columns as A.<name> and B.<name>
    only-in-folderA.csv      rows found only in the FolderA file
    only-in-folderB.csv      rows found only in the FolderB file
    errors.csv               malformed rows
    reconcile-summary.json   counts and processing time of the pair
```

```json
{
  "fileName": "January.csv",
  "counts": { "totalA": 4, "totalB": 4, "matched": 3, "onlyInA": 1, "onlyInB": 1, "malformedRows": 0 },
  "processingTimeMs": 10
}
```

The log goes to the console and to `logs/reconciliation.log` in the current folder.

## How it works

1. The settings are validated and the rule is loaded.
2. The files are paired by name (or every file with every file). A file found in only one folder is logged as missing.
3. The pairs run in parallel. For each pair, the rows of the B file are loaded by key, the A file is read row by row
   and each row goes to `matched.csv` or `only-in-folderA.csv`. The B rows left over go to `only-in-folderB.csv`.
4. The counts of all pairs are added up in `global-summary.json`.

### Large files

A pair with a file larger than `LargeFileThresholdMb` is not loaded into memory. Both files are read row by row and
split into `WorkerCount` bucket files by key, so a row of A and the matching row of B always end up in the same
bucket number. The buckets are then compared in parallel and deleted at the end.

### Parallelism

- `DegreeOfParallelism` limits how many pairs run at the same time.
- `WorkerCount` limits how many parts of one large pair run at the same time.
- So when several large pairs run together, up to `DegreeOfParallelism × WorkerCount` comparisons can run at once.
  This keeps the design simple; lower either setting to reduce it.
- The parts of a large pair write to the same output files through a lock, so their row order is not fixed.

The log shows the pairs and parts running at the same time:

```
[INF] Started Customers.csv
[INF] Started Orders.csv
[INF] Started Invoices.csv
[INF] Orders.csv is larger than 10 MB: splitting it into 4 parts
[INF] Finished Invoices.csv in 128 ms: 15428 matched, 2572 only in A, 1714 only in B, 0 malformed
[INF] Comparing Orders.csv part 1 of 4
[INF] Comparing Orders.csv part 2 of 4
```

## Error handling

- **Malformed row** (wrong number of fields, or a misplaced quote such as `INV"1`): logged, written to `errors.csv`,
  left out of the comparison. Reading continues.
- **Different headers:** rows are matched on the rule fields only. The output has the columns of both files; a column
  a file does not have is left empty.
- **Rule field missing from a file:** the pair is skipped and the reason is written in `global-summary.json`.
- **File that cannot be read:** the error is logged and written in `global-summary.json`; the other pairs continue.

## Code structure

```
src/CsvReconciliation.Cli               Program.cs: host, dependency injection, logging
src/CsvReconciliation.Core
  Configuration/                        settings and their validation
  Models/                               rule, row, pair, counts, summaries
  Repositories/                         reading and writing files (CSV with CsvHelper, JSON)
  Services/                             pairing, row key, comparison, splitting, one pair, the whole run
tests/CsvReconciliation.UnitTests
tests/CsvReconciliation.IntegrationTests
samples/                                sample folders, rule files and expected outputs
```

## Samples and tests

`samples/invoices` (rule `rules-invoice.json`), one scenario per file:

| File | Scenario |
|---|---|
| `January.csv` | matched, only in A, only in B; a row matches even though its amount differs |
| `February.csv` | keys with different case and surrounding spaces |
| `March.csv` | different headers |
| `April.csv` | malformed rows and a duplicate key |
| `May.csv` / `June.csv` | each exists in only one folder |

`samples/customers` (rule `rules-name.json`) matches on `FirstName` + `LastName`: different case, same first name with
a different last name, identical files, different headers and duplicate rows.

The expected results are in `samples/<set>/expected` (and `expected-all-against-all` for customers).

The integration test runs the tool on these samples and compares every output file with the expected one
(ignoring `processingTimeMs`). **If you change a sample, update its expected files too**, or the test will fail.

## Assumptions

- Files are paired by exact file name; column names are matched exactly as written in the header.
- Duplicate keys match one to one: 3 rows with the same key in A and 2 in B give 2 matched and 1 only in A.
- In `AllAgainstAll` mode, a large file is split once for every pair it is in, and the totals count each file
  once per pair.
