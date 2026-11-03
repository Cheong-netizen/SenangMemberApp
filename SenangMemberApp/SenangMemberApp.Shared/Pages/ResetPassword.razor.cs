using Microsoft.AspNetCore.Components;
using System;
using SenangMemberApp.Shared.Services;
using System.Threading.Tasks;

namespace SenangMemberApp.Shared.Pages
{
    public partial class ResetPassword : IDisposable
    {
        [Inject]
        private IMemberVerificationService VerificationService { get; set; } = default!;

        [Inject]
        private NavigationManager NavigationManager { get; set; } = default!;

        private string phoneNumber = "";
        private string inputOtpCode = "";
        private string verificationChallengeId = "";
        private bool isCodeSent = false;
        private bool isLoading = false;
        private bool isSuccess = false;
        private bool isPhonePadOpen = false;

        private void OpenPhonePad()
        {
            isPhonePadOpen = true;
        }

        private void OnPhoneSelected(string phone)
        {
            phoneNumber = phone;
            StateHasChanged();
        }
        private string errorMessage = "";
        private string successMessage = "";
        private int resendCountdown = 0;
        private bool isCooldownActive => resendCountdown > 0;
        private System.Threading.CancellationTokenSource? _countdownCts;


        private async Task StartResendCountdown(int seconds = 10)
        {
            _countdownCts?.Cancel();
            _countdownCts = new System.Threading.CancellationTokenSource();
            var token = _countdownCts.Token;

            resendCountdown = seconds;
            StateHasChanged();

            try
            {
                while (resendCountdown > 0 && !token.IsCancellationRequested)
                {
                    await Task.Delay(1000, token);
                    resendCountdown--;
                    StateHasChanged();
                }
            }
            catch (TaskCanceledException)
            {
                // Ignored when cancelled or disposed
            }
        }

        private async Task HandleSendCode()
        {
            if (isLoading || isCooldownActive) return;
            errorMessage = "";
            successMessage = "";

            if (string.IsNullOrWhiteSpace(phoneNumber))
            {
                errorMessage = "Please enter a valid phone number.";
                return;
            }

            isLoading = true;

            try
            {
                var challenge = await VerificationService.RequestCodeAsync(phoneNumber, "password-reset");
                verificationChallengeId = challenge.ChallengeId;
                isCodeSent = true;
                successMessage = $"A 6-digit verification code has been sent to your WhatsApp ({phoneNumber}).";
                _ = StartResendCountdown(challenge.ResendAfterSeconds);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or MemberVerificationException)
            {
                errorMessage = ex.Message;
            }
            catch (Exception)
            {
                errorMessage = "Failed to send WhatsApp verification code. Please try again.";
            }
            finally
            {
                isLoading = false;
                StateHasChanged();
            }
        }

        private async Task HandleResendCode()
        {
            if (isLoading || isCooldownActive)
            {
                return;
            }

            await HandleSendCode();
        }

        private async Task HandleVerifyCode()
        {
            errorMessage = "";
            successMessage = "";

            if (string.IsNullOrWhiteSpace(inputOtpCode))
            {
                errorMessage = "Please enter the 6-digit verification code.";
                return;
            }

            if (isLoading) return;
            isLoading = true;
            try
            {
                if (!await VerificationService.VerifyCodeAsync(verificationChallengeId, inputOtpCode.Trim()))
                {
                    errorMessage = "Incorrect or expired verification code. Please request a new code if needed.";
                    return;
                }
            }
            catch (Exception)
            {
                errorMessage = "Unable to verify the code. Please try again later.";
                return;
            }
            finally
            {
                isLoading = false;
            }

            isLoading = true;
            isSuccess = true;
            successMessage = "Verification successful! Password reset complete. Redirecting to login page...";

            StateHasChanged();

            await Task.Delay(1500);

            NavigationManager.NavigateTo("/", replace: true);
        }

        public void Dispose()
        {
            _countdownCts?.Cancel();
            _countdownCts?.Dispose();
        }
    }
}
