i hate hitler

To run project you need to:

1 - clone via `git clone https://github.com/DimaSribnyi/CurrencyTask.git`

2 - open solution via IDE and run https profile

To run tests with coverage you need to:

1 - open CurrencyTask solution folder

2 - run `dotnet test --collect:"XPlat Code Coverage"`

3 - tests will be added \CurrencyTask\CurrencyTests\TestResults\{runId}

Assumptions Made

1 - Authorization is limited to JWT token validation only.

2 - Simple error handling via middleware

3 - Simple swagger config

Possible Future Enhancements

1 - Implement full OAuth2 flow.

2 - Add support for multiple authentication schemes.

3 - Centralized error handling and problem details.

4 - Logging improvements via Kibana. 

5 - Swagger config improvement

6 - Support multiple currency providers via the factory pattern, allowing dynamic switching or fallback.

7 - Persist cache in distributed cache (Redis, Memcached) for scalability in multi-instance deployments.

8 - Add localization and support for multiple languages/cultures.
