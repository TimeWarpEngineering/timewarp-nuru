# RR-ci-tool-02 by grok-4.7 (reviewer-grok)

RR-ci-tool-02 Revise
Independence: different model from the raiser. Unset `attestation.mode` is Warn (`attestation-config.cs:20`, `:65`). This repo leaves the key commented out (`.tools/timewarp/dev-cli/dev.jsonc:13-24`). A pull-request build (`workflow-command.cs:305-308`) and a green-key skip (`workflow-command.green-key.cs:23-26`) both verify `HEAD`. A missing note prints "pull master locally so ganda can attest" (`attestation-verify-runner.cs:171-172`) and the warn banner tells the operator to set `attestation.mode` to `require` (`release-pipeline.gates.cs:274-282`). The Design (`attestation-config.cs:11-17`) says one key covers every mode, the pull-request default is Warn, and the one-line advisory is repeated before the success banner. That repeat is what `workflow-command.cs:395-398` does.
Disproof tried: a pull-request path that skips attestation, or a default other than Warn. Both the build and the skip call the step with `DefaultPrAttestationMode`. A valid note returns before the banner.
Corrected claim: Opportunity. The pull-request check is the designed Warn path, and the second print is specified. The pull-master sentence cannot attest the tree under test: checkout of a pull request is not master, and attesting master writes a note for a different tree. Setting the shared mode to `require` would abort those same unattested pull requests, and it would bind release as well. Fix: on a pull request, do not say to pull master or to set the shared mode to `require`. Keep Warn.


Status: complete
