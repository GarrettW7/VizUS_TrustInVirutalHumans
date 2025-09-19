from chattyChad import getchadsOpinion


def getResponse(message):
    # Call the getchadsOpinion function from chattyChad.py
    response = getchadsOpinion(message, "the chat history so far is: " + message)
    return response

def process_text(text):
    return text.lower() + " processed"
