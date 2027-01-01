namespace JerryWorkstation.Core;

public static partial class Knowledge
{
    // Titles and verification excerpts must match the linked Chinese articles verbatim.
    private static ComponentInfo Translate(ComponentInfo original)
    {
        var (direction, guidance) = original.Id switch
        {
            "react" => ("Build browser-based data tables with filters, paging and forms.",
                "The student management example compares array and paged responses so the list can read the API format correctly."),
            "aspnet" => ("Provide C# APIs for reading and updating records.",
                "Start with the controller template, register services and routes in Program.cs, then test requests in Swagger."),
            "sqlserver" => ("Store business records with relationships, transactions and concurrent edits.",
                "A notes and revisions example covers foreign keys, version checks, index design and logical reads."),
            "winui" => ("Create Windows tools with multiple pages and retained state.",
                "NavigationView handles menu choices and Frame changes pages. Persist data separately to keep it across restarts."),
            "docker" => ("Package a web API as a container image.",
                "Publish with an SDK image, copy the output to a runtime image, map ports and check the health endpoint."),
            "iis" => ("Host enterprise websites and APIs on Windows Server.",
                "Configure site bindings and folder permissions. Check that the health endpoint returns JSON before connecting the frontend."),
            "fastapi" => ("Expose Python business logic through validated HTTP endpoints.",
                "Define Pydantic models, inject database sessions and substitute dependencies in test clients."),
            "nginx" => ("Serve static pages and proxy requests to backend APIs.",
                "Compare proxy configurations that keep or strip the API prefix. Check that the health endpoint does not return HTML."),
            "tauri" => ("Reuse a web UI with Rust commands for local files and exports.",
                "React calls registered Rust commands that validate arguments and return results. The article also covers PDF handling."),
            "winforms" => ("Build desktop utilities with forms, dialogs and custom drawing.",
                "Examples of file access, image slideshows and GDI+ drawing illustrate control interaction and cross-thread updates."),
            "rtkquery" => ("Cache API data and refresh React lists after edits.",
                "Student updates invalidate cache tags so active list or detail subscriptions fetch the new data."),
            "signalr" => ("Send record changes to connected users in real time.",
                "After a database commit, a hub broadcasts the changed ID so browsers can refresh the affected cache."),
            "express" => ("Handle HTTP routes, sessions and page requests in Node.js.",
                "Examples cover routing, parameters, shared error handling, a React development proxy and container deployment."),
            "efcore" => ("Map .NET entities, manage relationships and run migrations.",
                "The notes and revisions example explains the database context, relationship configuration, delete behavior and change tracking."),
            "mongodb" => ("Store documents with bounded child collections.",
                "The example splits growing histories into a separate collection and tests aggregation and indexes."),
            "sqlite" => ("Keep data in a local file or isolate API test data.",
                "The FastAPI example creates a temporary test.db and replaces the database dependency with an independent session."),
            "compose" => ("Start the frontend, API and database together.",
                "The browser uses a host port. The frontend container finds the API by service name and the API reaches the database on a private network."),
            "vite" => ("Create a frontend project, proxy development calls and build static assets.",
                "The examples distinguish development proxies from production paths and cover environment variables, aliases and subdirectory hosting."),
            "swagger" => ("Explore an API definition and send test requests.",
                "Check the OpenAPI document, verify that the UI loads and send a request from the page."),
            "playwright" => ("Automate key business workflows in a browser.",
                "Launch Chromium from a C# console app, locate controls and run asynchronous assertions."),
            "xunit" => ("Verify API routing, status codes and response content.",
                "Use WebApplicationFactory to check both media type and body so HTML responses cannot pass as valid API data."),
            "git" => ("Manage branches, merges and release tags.",
                "The article explains working files, staging, remote synchronization, conflict resolution and tags."),
            "closedxml" => ("Export Excel reports with correctly typed IDs and values.",
                "Write IDs as text and amounts as numbers, then reopen the workbook to check the output."),
            "ortools" => ("Schedule work around skills, shifts and equipment constraints.",
                "Use optional time intervals, select one person per task and add no-overlap constraints to prevent double booking."),
            "lightgbm" => ("Estimate work hours from work orders and workload data.",
                "The example uses ActualEngineeringHours and categorical encoding, limits residual corrections and applies fallback estimates."),
            "onnx" => ("Run local inference and entity recognition in C#.",
                "Pin the model, vocabulary and label mappings. Inspect InferenceSession inputs before running inference."),
            "lucene" => ("Search local documents by text or exact identifier.",
                "Use distinct fields for exact IDs and tokenized titles. Test in memory before updating and deduplicating documents."),
            "rag" => ("Retrieve relevant passages and cite their sources.",
                "The article covers vocabulary, embeddings and cosine similarity for retrieving traceable passages before generation."),
            "router" => ("Organize layouts, route parameters and navigation in React.",
                "The React Router v8 examples import declarative and object routing APIs from react-router."),
            "jwt" => ("Authenticate API requests with bearer tokens.",
                "The article compares HS256 and RS256, discusses claim boundaries and sends tokens in the Authorization header over HTTPS."),
            "adonet" => ("Access SQL Server with parameters, stored procedures and bulk operations.",
                "Examples use Microsoft.Data.SqlClient and SqlParameter with transactions, SqlBulkCopy and table-valued parameters."),
            "pdm" => ("Integrate drawing revisions, configuration data and Excel checks.",
                "Use file IDs and controlled revisions to locate drawings. Separate lookup, permission checks, preview and writes."),
            _ => throw new InvalidOperationException($"Missing translation for {original.Id}")
        };
        return original with
        {
            Category = Areas.Single(a => a.Zh == original.Category).En,
            Name = original.Id == "rag" ? "Vector search & RAG" : original.Name,
            Direction = direction, Guidance = guidance
        };
    }
}
