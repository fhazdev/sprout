# Set up AWS and Google sign-in

This creates one environment. Do it for dev first, then again for prod. The commands are the same for both: [step 2](#2-choose-the-account) sets which one they change.

You need the AWS CLI, Terraform 1.15 and PowerShell 7. Set up [Neon](neon.md) first, because you will need its connection strings.

Nothing here should cost money at Sprout's size. AWS emails you if an account reaches $5 in a month.

## 1. Create the AWS accounts

Do this once, signed in to your existing AWS account as an administrator, and not as the root user.

1. Create the organization. Skip this if you already have one.

   ```powershell
   aws organizations create-organization --feature-set ALL
   ```

2. Create both accounts. Each needs an email address that no other AWS account uses. With Gmail, you can add `+sprout-dev` before the `@`.

   ```powershell
   aws organizations create-account --account-name sprout-dev --email "<email for dev>" --tags Key=Project,Value=Sprout
   aws organizations create-account --account-name sprout-prod --email "<email for prod>" --tags Key=Project,Value=Sprout
   ```

3. After a minute or two, list the accounts and note the two new IDs. Keep them out of this repo.

   ```powershell
   aws organizations list-accounts --query "Accounts[].[Name,Id,Status]" --output table
   ```

4. Add both accounts to `~\.aws\config`. The role is one that AWS creates in every new account.

   ```ini
   [profile sprout-dev]
   role_arn = arn:aws:iam::<dev account ID>:role/OrganizationAccountAccessRole
   source_profile = <your existing profile>
   region = us-west-2

   [profile sprout-prod]
   role_arn = arn:aws:iam::<prod account ID>:role/OrganizationAccountAccessRole
   source_profile = <your existing profile>
   region = us-west-2
   ```

## 2. Choose the account

Run this in every new terminal, from the root of the repo. The later steps use these variables.

```powershell
$environment = "dev" # or "prod"
$env:AWS_PROFILE = "sprout-$environment"
$account = aws sts get-caller-identity --query Account --output text
$state = "sprout-$environment-terraform-state-$account"
$account
```

Check that it prints the right account's ID before you go on.

## 3. Run the bootstrap

This creates what Terraform and GitHub need before they can manage the rest: storage for Terraform's state, sign-in for GitHub Actions, and the web address's certificate.

```powershell
aws s3api create-bucket --bucket $state --region us-west-2 --create-bucket-configuration LocationConstraint=us-west-2

cd infra/bootstrap
terraform init -reconfigure "-backend-config=bucket=$state"
terraform apply "-var=environment=$environment"
cd ../..
```

Terraform should offer to import the bucket and create everything else. It should never offer to destroy anything.

## 4. Add the certificate's DNS record

1. In Cloudflare, open `franciscoherrera.me`, then **DNS**.
2. Add the CNAME that the bootstrap printed as `certificate_dns_record`. Set it to **DNS only**.
3. Wait until this prints `ISSUED`. It usually takes a few minutes.

   ```powershell
   aws acm list-certificates --region us-east-1 --query "CertificateSummaryList[].[DomainName,Status]" --output table
   ```

Leave the record in place. AWS uses it to renew the certificate.

## 5. Create the Google sign-in client

In the [Google Cloud Console](https://console.cloud.google.com):

1. Create a project called `Sprout`. Dev and prod can share it.
2. Open **Google Auth Platform** and complete the setup. Choose **External** as the audience.
3. Under **Audience**, publish the app. Otherwise only the test users you list can sign in. Sprout's own allowlist still decides who gets in.
4. Under **Clients**, create a client of type **Web application**. Android uses this one too, because it signs in through Cognito.

   | | Dev | Prod |
   |---|---|---|
   | Name | `Sprout dev` | `Sprout prod` |
   | Authorized JavaScript origin | `https://sprout-dev-franciscoherrera.auth.us-west-2.amazoncognito.com` | `https://sprout-prod-franciscoherrera.auth.us-west-2.amazoncognito.com` |
   | Authorized redirect URI | `https://sprout-dev-franciscoherrera.auth.us-west-2.amazoncognito.com/oauth2/idpresponse` | `https://sprout-prod-franciscoherrera.auth.us-west-2.amazoncognito.com/oauth2/idpresponse` |

5. Save the client ID and secret in your password manager.

## 6. Save the settings

These stay out of the repo. Paste this function into the terminal first:

```powershell
function Save-SproutSetting($Name) {
    $value = Read-Host $Name -MaskInput
    aws ssm put-parameter --name "/sprout/$environment/$Name" --type SecureString --value $value `
        --tags Key=Project,Value=Sprout "Key=Environment,Value=$environment"
}
```

Then run these **one at a time**, and paste each value when asked, without quotes. If you paste them all at once, the next command could be saved as a value. What you paste is hidden, and is not kept in your command history.

```powershell
Save-SproutSetting "terraform/alert-email"          # where cost alerts are sent
Save-SproutSetting "terraform/google-client-id"
Save-SproutSetting "terraform/google-client-secret"
Save-SproutSetting "api/ConnectionStrings/Sprout"   # "Dev app" or "Prod app" from the Neon guide
Save-SproutSetting "api/Access/OwnerEmail"          # your Google account's email
Save-SproutSetting "migrations/connection-string"   # "Dev migrations" or "Prod migrations" from the Neon guide
```

For prod, check that both connection strings belong to Neon's `production` branch. The first deployment creates tables wherever the migrations string points.

To change one later, run the same `put-parameter` command with `--overwrite` in place of `--tags` and its values. The API reads its settings when it starts, so a change reaches it after the next deployment.

## 7. Create the environment

```powershell
cd infra
terraform init -reconfigure "-backend-config=bucket=$state"
terraform apply "-var=environment=$environment"
cd ..
```

Read the plan before you accept it. The first run takes several minutes, mostly for CloudFront.

If it stops with "Your account must be verified before you can add new CloudFront resources", open a case with AWS Support from this account. New accounts can get this. Run the last `terraform apply` again once they confirm.

Then add the CNAME it prints as `dns_record` in Cloudflare, set to **DNS only**.

The address will not work yet. The API and web app are empty until the first deployment, which is the next step.

For prod, AWS also emails you to confirm the alarm subscription. No alarms arrive until you accept.

## 8. Let GitHub deploy

Do these in order. For prod, turning deployments on before step 3 would let one through without your approval.

1. On GitHub, open the repo's **Settings**, then **Environments**. Create `dev` or `prod` if it is not there.
2. In it, under **Deployment branches and tags**, choose **Selected branches and tags** and add `main`. Without this, any branch could deploy.
3. For prod only, turn on **Required reviewers** and add yourself. Nothing reaches prod until you approve it.
4. Save the account ID as a secret, which hides it in the public logs:

   ```powershell
   gh secret set "AWS_ACCOUNT_ID_$($environment.ToUpper())" --body $account
   ```

5. Turn deployments on. The value lists every environment that is set up:

   ```powershell
   gh variable set DEPLOY_TO --body "dev"        # when setting up dev
   gh variable set DEPLOY_TO --body "dev prod"   # when setting up prod
   ```

6. Under **Actions**, open the latest **CI** run on `main` and choose **Re-run all jobs**. After this, every merge deploys by itself.

Prod is deployed after dev, and waits for you. When GitHub emails you, open the run, choose **Review deployments** and approve it.

If the deployment skips **Dev** or **Prod**, GitHub has not picked up the new variable. Merge any change instead, which starts a fresh run.

The last step of the deployment checks the address from outside. If only that step fails, check the DNS record from step 7.

## 9. Run the telemetry job on dev

In prod, this runs by itself every day. In dev it only runs when you ask, so that it does not wake the database. With dev chosen in step 2:

```powershell
aws lambda invoke --function-name sprout-dev-telemetry-job --cli-read-timeout 310 "$env:TEMP\telemetry-job.json"
```

It worked if the answer has no `FunctionError`. If it does, the reason is in the `/aws/lambda/sprout-dev-telemetry-job` log group. The job adds up every full day whose logs dev still has, which is about 6 days.

To save Neon's usage as well, first [create an API key](neon.md#8-create-an-api-key-for-usage-figures).

## 10. Check prod

1. Open <https://sprout.franciscoherrera.me> and sign in with the owner's Google account. Prod has no sample lists, so it starts empty.
2. Accept the subscription in the email from AWS, if you have not yet.
3. Send yourself a test alert, with prod chosen in step 2. An email should arrive within a few minutes. The alarm then resets itself.

   ```powershell
   aws cloudwatch set-alarm-state --alarm-name sprout-prod-server-errors --state-value ALARM --state-reason "Testing the alert email"
   ```

4. The day after, open **Account**, then **Report**. It should show the first day.
5. [Back up production and test the backup](neon.md#7-back-up-production).

## Good to know

- **To pause deployments,** remove the environment from `DEPLOY_TO`, or set it to `none`.
- **To undo a change,** revert it with a pull request, as with any other change. Don't re-run an old deployment: it stops, because `main` has moved on. Reverting does not undo database migrations, so those need a new migration.
- **If several runs wait for approval for prod,** approve the newest and reject the others. Only the newest commit on `main` can be deployed.
- **Prod stops before deleting or replacing anything in AWS.** If you meant to, run step 7 for prod by hand, then re-run the deployment.
- **Switching between dev and prod:** use a new terminal, repeat step 2, then the `terraform init` line. Terraform stops if the environment does not match the account.
- **Changing the Google secret:** save the new one, then run step 7 again.
- **The state is private.** It holds the Google secret and the alert address, because Terraform reads them. Never copy the state out of its bucket.
- **Bootstrap changes** are applied by hand, by running step 3 again without the first command. GitHub Actions cannot change its own access, and pull requests have no access to prod.
