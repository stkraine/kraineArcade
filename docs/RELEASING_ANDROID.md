# Releasing to Google Play

`.github/workflows/release-android.yml` builds a signed Android App Bundle and can upload it to the
**internal testing** track. Promotion to production is done by hand in Play Console.

## One-time setup

1. **Play Console account.** Register as a developer and create the app. The package name is
   `com.stkraine.karcade` and cannot change after the first upload.
2. **Upload key.** Create it outside the repository, and back up the file and passwords:

   ```bash
   keytool -genkeypair -v -keystore ~/karcade-upload.keystore -alias karcade \
     -keyalg RSA -keysize 4096 -validity 10000
   ```

   Keep Play App Signing enabled so Google holds the app signing key.
3. **GitHub environment.** In Settings → Environments, create `google-play`. Under deployment
   branches and tags, allow only the `main` branch and `v*` tags. Optionally require a reviewer.
4. **Environment secrets.**

   ```bash
   base64 -w0 ~/karcade-upload.keystore | gh secret set ANDROID_KEYSTORE_BASE64 --env google-play
   gh secret set ANDROID_KEYSTORE_PASS --env google-play
   gh secret set ANDROID_KEYALIAS_NAME --env google-play   # karcade
   gh secret set ANDROID_KEYALIAS_PASS --env google-play
   ```

   The `UNITY_*` repository secrets used by the tests are reused.
5. **First upload by hand.** Run the workflow manually with `upload` off, download the `.aab`
   artifact, and upload it to the internal testing track in Play Console.
6. **API access.** In Google Cloud, enable the Google Play Android Developer API, create a service
   account and a JSON key. In Play Console → Users and permissions, invite the service account's
   email and give it permission to release this app to testing tracks. Then:

   ```bash
   gh secret set PLAY_SERVICE_ACCOUNT_JSON --env google-play < service-account.json
   gh variable set PLAY_UPLOAD --body true
   ```

   Delete the local JSON file afterwards. Once the app's first release is published, you can set the
   variable `PLAY_RELEASE_STATUS` to `completed` so testers get builds without a manual step.

## Releasing

```bash
git switch main && git pull
git tag v1.0.0 && git push origin v1.0.0
```

The tag sets the version name; the workflow run number sets the version code. If this workflow is
renamed or recreated the run number restarts, and Play will reject the lower version code.

## Nightly releases

`.github/workflows/nightly-release.yml` runs every night (07:23 UTC). If `Assets`, `Packages` or
`ProjectSettings` on `main` changed since the last successful Play upload and the tests passed, it
tags the next patch version and starts the release. So merging is enough to ship.

- **Pause:** Actions → Nightly release → ⋯ → Disable workflow.
- **Check what it would do:** run it manually with `dry_run` ticked.
- **New minor or major version:** push that tag yourself (such as `v1.1.0`); later nights continue from it.
- A failed release is retried the next night.
- GitHub turns off scheduled workflows in public repositories after 60 days without activity, and
  may start them late.

## Before production

- Complete the store listing, privacy policy, data safety, content rating and target audience forms.
  An app aimed at children must also meet the Families policy.
- Newer personal developer accounts must run a closed test before they can apply for production
  access; Play Console shows the current requirement.
- Set an app icon; the project does not define one yet.
- This repository is public, so signed-in GitHub users can download the workflow's `.aab` artifact.
